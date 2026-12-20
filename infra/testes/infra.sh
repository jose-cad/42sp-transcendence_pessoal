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

abre_banco() { # usuário banco
  local var="POSTGRES_SENHA_${1^^}"
  docker compose exec -T -e PGPASSWORD="${!var}" postgres psql -h postgres -U "$1" -d "$2" -c 'select 1'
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

env_example_nao_sobe() {
  local saida
  if saida=$(env -i PATH="$PATH" HOME="$HOME" docker compose --env-file .env.example config 2>&1); then
    return 1
  fi
  grep -q 'is missing a value' <<<"$saida"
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

LOGS=$(docker compose logs --no-color 2>/dev/null)
verificar "logs capturados" test -n "$LOGS"
for nome in $(grep -oE '^[A-Z_]*(SENHA|TOKEN|CHAVE)[A-Z_]*' .env); do
  verificar "nenhum segredo nos logs ($nome)" sem_segredo "$LOGS" "${!nome}"
done

if [ "$FALHAS" -ne 0 ]; then echo "Há verificações com falha."; exit 1; fi
echo "Todas as verificações passaram."
