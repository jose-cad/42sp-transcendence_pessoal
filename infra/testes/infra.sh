#!/usr/bin/env bash
# Testes de fumaça da infraestrutura: rode com o sistema de pé.
# Cada tarefa acrescenta as suas verificações. Sai com erro se alguma falhar.
cd "$(dirname "$0")/../.." || exit 1

if [ ! -f .env ]; then
  echo "FALHOU .env não existe (copie o .env.example e preencha)"
  exit 1
fi
set -a; . ./.env; set +a

FALHAS=0

# passa se o comando sair com 0
verificar() {
  local desc=$1; shift
  if "$@" >/dev/null 2>&1; then echo "ok     $desc"; else echo "FALHOU $desc"; FALHAS=1; fi
}

# passa se o comando falhar
recusar() {
  local desc=$1; shift
  if "$@" >/dev/null 2>&1; then echo "FALHOU $desc"; FALHAS=1; else echo "ok     $desc"; fi
}

# repete o comando de 2 em 2 s, por até 120 s, até ele sair com 0
esperar() {
  local servico=$1; shift
  local i
  for i in $(seq 60); do
    if "$@" >/dev/null 2>&1; then echo "ok     $servico pronto"; return 0; fi
    sleep 2
  done
  echo "FALHOU $servico não ficou pronto em 120 s"; FALHAS=1
}

saudavel() {
  [ "$(docker inspect -f '{{.State.Health.Status}}' "$(docker compose ps -q "$1")")" = healthy ]
}

# psql dentro do container postgres; o 3º argumento é o resto da string de conexão
psql_como() { # usuário banco "host=... sslmode=..."
  local var="POSTGRES_SENHA_${1^^}"
  docker compose exec -T -e PGPASSWORD="${!var}" postgres \
    psql "dbname=$2 user=$1 $3" -c 'select 1'
}

# a conexão confere o certificado do servidor (a CA fica em /certs/ca.crt no container postgres)
abre_banco() { # usuário banco
  psql_como "$1" "$2" "host=postgres sslmode=verify-full sslrootcert=/certs/ca.crt"
}

sem_portas_fora_do_nginx() {
  ! docker compose ps --format '{{.Service}} {{.Ports}}' | grep -v '^nginx ' | grep -q -e '->'
}

rabbitmq_sem_plugins() {
  local saida
  saida=$(docker compose exec -T rabbitmq rabbitmq-plugins -q list --enabled --minimal) && [ -z "$saida" ]
}

rabbitmq_usuarios() {
  local saida
  saida=$(docker compose exec -T rabbitmq rabbitmqctl list_users -q) || return 1
  grep -qw frota <<<"$saida" && ! grep -qw guest <<<"$saida"
}

# fila e tipo: as três filas são quorum e têm a espera crescente
topologia_filas() {
  local saida f
  saida=$(docker compose exec -T rabbitmq rabbitmqctl list_queues -q name type arguments) || return 1
  for f in core.eventos cobranca.eventos leitura.pedidos; do
    grep -E "^${f//./\\.}[[:space:]]+quorum[[:space:]]" <<<"$saida" | grep -q x-delayed-retry-type || return 1
  done
}

# fila evento: uma por linha; cada evento tem a sua fila
LIGACOES="cobranca.eventos locadora.excluida
cobranca.eventos motorista.salvo
cobranca.eventos motorista.anonimizado
cobranca.eventos carro.salvo
cobranca.eventos locacao.iniciada
cobranca.eventos locacao.encerrada
cobranca.eventos whatsapp.envio_solicitado
cobranca.eventos leitura.imagem_lida
cobranca.eventos leitura.aviso_pix_lido
core.eventos conversa.mensagem_recebida
core.eventos conversa.mensagem_enviada
core.eventos conversa.precisa_resposta
core.eventos whatsapp.conexao_atualizada
core.eventos alerta.criado
core.eventos alerta.atualizado
core.eventos painel.mudou
core.eventos motorista.situacao_mudou
leitura.pedidos leitura.imagem_solicitada"

topologia_ligacoes() {
  local saida fila evento
  saida=$(docker compose exec -T rabbitmq rabbitmqctl list_bindings -q source_name destination_name routing_key) || return 1
  [ "$(grep -c '^frota[[:space:]]' <<<"$saida")" -eq 18 ] || return 1
  while read -r fila evento; do
    grep -qE "^frota[[:space:]]+${fila//./\\.}[[:space:]]+${evento//./\\.}\$" <<<"$saida" || return 1
  done <<<"$LIGACOES"
}

env_example_nao_sobe() {
  local saida
  if saida=$(env -i PATH="$PATH" HOME="$HOME" docker compose --env-file .env.example config 2>&1); then
    return 1
  fi
  grep -q 'is missing a value' <<<"$saida"
}

# roda um comando no container certs, que tem a CA e todos os certificados em /certs
no_certs() { docker compose run --rm --no-deps -T certs "$@"; }

servicos_com_certificado="nginx postgres rabbitmq core cobranca evolution"

certificados_assinados_pela_ca() {
  local s
  for s in $servicos_com_certificado; do
    no_certs openssl verify -CAfile /certs/ca/ca.crt "/certs/$s/servidor.crt" || return 1
  done
}

certificados_com_extensoes() {
  local s
  no_certs sh -c '
    for s in '"$servicos_com_certificado"'; do
      saida=$(openssl x509 -in /certs/$s/servidor.crt -noout -ext authorityKeyIdentifier) || exit 1
      [ -n "$saida" ] || exit 1
    done
    openssl x509 -in /certs/ca/ca.crt -noout -ext keyUsage | grep -q "Certificate Sign"
  '
}

nginx_vale_para_localhost() {
  no_certs openssl x509 -in /certs/nginx/servidor.crt -noout -ext subjectAltName | grep -q 'DNS:localhost'
}

http_redireciona() {
  [ "$(curl -s -o /dev/null -w '%{http_code} %{redirect_url}' http://localhost/)" = "301 https://localhost/" ]
}

nginx_nao_grava_url() {
  # passa se o CPF NÃO aparece no log
  curl -sk -o /dev/null https://localhost/api/motoristas/por-cpf/52998224725 || return 1
  local logs
  logs=$(docker compose logs --no-color nginx 2>&1) || return 1
  ! grep -qF -- 52998224725 <<<"$logs"
}

impressao_da_ca() { no_certs openssl x509 -in /certs/ca/ca.crt -noout -fingerprint -sha256; }

certificados_nao_mudam() {
  local antes depois
  antes=$(impressao_da_ca) && [ -n "$antes" ] || return 1
  docker compose run --rm --no-deps -T certs >/dev/null || return 1
  depois=$(impressao_da_ca)
  [ "$antes" = "$depois" ]
}

api_saude_pelo_nginx() {
  [ "$(curl -sk https://localhost/api/saude)" = '{"status":"ok"}' ]
}

# código HTTP de /interno/saude, chamado de dentro da rede com a CA do projeto; $1 = argumentos extras do curl
saude_cobranca() {
  docker compose run --rm -T curl -s -o /dev/null -w '%{http_code}' "$@" https://cobranca:8443/interno/saude
}

cobranca_saude_com_token() { [ "$(saude_cobranca -H "X-Interno-Token: $INTERNO_TOKEN")" = 200 ]; }
cobranca_saude_sem_token() { [ "$(saude_cobranca)" = 401 ]; }
# %69 = "i": o filtro não pode depender do texto bruto do caminho
cobranca_caminho_codificado_sem_token() {
  [ "$(docker compose run --rm -T curl --path-as-is -s -o /dev/null -w '%{http_code}' https://cobranca:8443/%69nterno/saude)" = 401 ]
}
# exemplo da spec 6.2: R$300 de proporcional + R$600 de caução
cobranca_calcula_assinatura() {
  docker compose run --rm -T curl -s -X POST -H "X-Interno-Token: $INTERNO_TOKEN" -H 'Content-Type: application/json' \
    -d '{"precoSemanal":600.00,"semanasCaucao":1,"dataRetirada":"2026-10-21","diaRodizio":5}' \
    https://cobranca:8443/interno/calculos/assinatura | grep -q '"total":900.00'
}

leitura_consumindo() {
  docker compose exec -T rabbitmq rabbitmqctl list_consumers -q queue_name | grep -qx 'leitura.pedidos'
}

cobranca_consumindo() {
  docker compose exec -T rabbitmq rabbitmqctl list_consumers -q queue_name | grep -qx 'cobranca.eventos'
}

core_consumindo() {
  docker compose exec -T rabbitmq rabbitmqctl list_consumers -q queue_name | grep -qx 'core.eventos'
}

# código HTTP da listagem de instâncias; a rota lê o banco, então o 200 também prova o TLS com o Postgres
evolution_instancias() { # argumentos extras do curl
  docker compose run --rm -T curl -s -o /dev/null -w '%{http_code}' "$@" https://evolution:8080/instance/fetchInstances
}
evolution_com_a_chave() { [ "$(evolution_instancias -H "apikey: $EVOLUTION_CHAVE")" = 200 ]; }
evolution_sem_a_chave() { [ "$(evolution_instancias)" = 401 ]; }

exchange_evolution() {
  docker compose exec -T rabbitmq rabbitmqctl list_exchanges -q name type | grep -qE '^evolution[[:space:]]+topic$'
}

sem_segredo() { ! grep -qF -- "$2" <<<"$1"; } # saída-dos-logs valor

esperar postgres saudavel postgres
esperar rabbitmq saudavel rabbitmq

verificar "postgres saudável" saudavel postgres
verificar "rabbitmq saudável" saudavel rabbitmq

BANCOS="core cobranca evolution"
for u in $BANCOS; do
  verificar "$u abre o banco $u" abre_banco "$u" "$u"
  for b in $BANCOS; do
    [ "$b" = "$u" ] || recusar "$u não abre o banco $b" abre_banco "$u" "$b"
  done
done

verificar "nenhuma porta publicada fora do nginx" sem_portas_fora_do_nginx
verificar "RabbitMQ sem plugins" rabbitmq_sem_plugins
verificar "RabbitMQ com o usuário frota e sem o guest" rabbitmq_usuarios
verificar ".env.example não sobe o projeto" env_example_nao_sobe
verificar "topologia: filas quorum com espera crescente" topologia_filas
verificar "topologia: ligações" topologia_ligacoes

esperar nginx curl -sk -o /dev/null https://localhost/
esperar core curl -skf https://localhost/api/saude
esperar cobranca cobranca_saude_com_token
esperar leitura leitura_consumindo
esperar core-consumidor core_consumindo
esperar cobranca-consumidor cobranca_consumindo
esperar evolution evolution_com_a_chave

verificar "http redireciona para https" http_redireciona
verificar "https responde" curl -sk -o /dev/null https://localhost/
verificar "certificados assinados pela CA" certificados_assinados_pela_ca
verificar "certificados com as extensões exigidas" certificados_com_extensoes
verificar "certificado do nginx vale para localhost" nginx_vale_para_localhost
recusar "Postgres recusa conexão sem TLS" psql_como cobranca cobranca "host=postgres sslmode=disable"
verificar "Postgres aceita verify-full" psql_como cobranca cobranca "host=postgres sslmode=verify-full sslrootcert=/certs/ca.crt"
recusar "Postgres recusa nome fora do certificado" psql_como cobranca cobranca "host=127.0.0.1 sslmode=verify-full sslrootcert=/certs/ca.crt"
recusar "RabbitMQ sem a porta 5672" docker compose exec -T rabbitmq bash -c 'exec 3<>/dev/tcp/127.0.0.1/5672'
verificar "RabbitMQ com TLS na 5671" no_certs openssl s_client -connect rabbitmq:5671 -CAfile /certs/ca/ca.crt -verify_return_error -verify_hostname rabbitmq -brief </dev/null
verificar "api/saude pelo nginx" api_saude_pelo_nginx
verificar "nginx não grava a URL no log" nginx_nao_grava_url
verificar "certificados não mudam na segunda subida" certificados_nao_mudam
verificar "cobrança: /interno/saude com o token" cobranca_saude_com_token
verificar "cobrança: /interno/saude sem o token" cobranca_saude_sem_token
verificar "cobrança: caminho codificado sem token" cobranca_caminho_codificado_sem_token
verificar "cobrança calcula o exemplo da spec" cobranca_calcula_assinatura
verificar "leitura consumindo leitura.pedidos" leitura_consumindo
verificar "core consumindo core.eventos" core_consumindo
verificar "cobrança consumindo cobranca.eventos" cobranca_consumindo
verificar "evolution exige a chave" evolution_sem_a_chave
verificar "evolution com a chave" evolution_com_a_chave
verificar "exchange evolution" exchange_evolution

LOGS=$(docker compose logs --no-color 2>/dev/null)
verificar "logs capturados" test -n "$LOGS"
for nome in $(grep -oE '^[A-Z_]*(SENHA|TOKEN|CHAVE)[A-Z_]*' .env); do
  verificar "nenhum segredo nos logs ($nome)" sem_segredo "$LOGS" "${!nome}"
done

if [ "$FALHAS" -ne 0 ]; then echo "Há verificações com falha."; exit 1; fi
echo "Todas as verificações passaram."
