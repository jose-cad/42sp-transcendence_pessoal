# Contrato de eventos

Este documento descreve as mensagens que os serviços trocam pelo RabbitMQ: quem publica, para qual fila vai e quais campos traz. Quem escreve um publicador ou um consumidor segue estes nomes e tipos exatamente.

## Convenções

- JSON em UTF-8, com campos em camelCase.
- Ids são uuid, sempre como texto (string).
- Data sem hora: `"2026-10-21"`.
- Data e hora: UTC, no formato ISO 8601, terminando em `Z` (ex.: `"2026-10-21T17:32:05Z"`).
- Horário de comprovante: `"HH:mm:ss"`, no horário de Brasília, como aparece no papel.
- Dinheiro: número JSON com 2 casas (`600.00`). No C# é `decimal`; no Java, `BigDecimal`. Nunca ponto flutuante.
- Enums em MAIÚSCULAS (ex.: `KM_1250`).
- Telefone só com dígitos e DDI (ex.: `"5511987654321"`).
- Campo sem valor vai como `null`. Nunca some do JSON.
- Entrega "pelo menos uma vez": a mesma mensagem pode chegar duas vezes. Todo consumidor ignora um `id` que já processou (a leitura não tem banco; ver o fim da seção de falhas).

## Envelope

Toda mensagem tem o mesmo envelope:

| Campo | Tipo JSON | Descrição |
|---|---|---|
| `id` | string (uuid) | Id único da mensagem. Usado para ignorar repetições. |
| `evento` | string | Nome do evento (igual à *routing key*). |
| `correlacao` | string (uuid) | Liga mensagens que fazem parte do mesmo pedido. |
| `locadoraId` | string (uuid) | Locadora dona do dado. |
| `ocorridoEm` | string (data e hora UTC) | Quando o fato aconteceu. |
| `dados` | objeto | Conteúdo do evento, descrito em cada seção. |

## Topologia do RabbitMQ

- Exchange `frota`: tipo `topic`, durável. A *routing key* é o nome do evento.
- Três filas duráveis do tipo quorum:
  - `core.eventos`: eventos que chegam ao core.
  - `cobranca.eventos`: eventos que chegam à cobrança.
  - `leitura.pedidos`: pedidos de leitura de imagem, para o serviço de leitura.
- As ligações não usam curinga (`*` ou `#`). Um `motorista.*` pegaria também o `motorista.situacao_mudou`, que vai para o core e não para a cobrança.

São 18 ligações, uma por evento:

| Evento | Publica | Fila |
|---|---|---|
| `locadora.excluida` | core | `cobranca.eventos` |
| `motorista.salvo` | core | `cobranca.eventos` |
| `motorista.anonimizado` | core | `cobranca.eventos` |
| `carro.salvo` | core | `cobranca.eventos` |
| `locacao.iniciada` | core | `cobranca.eventos` |
| `locacao.encerrada` | core | `cobranca.eventos` |
| `whatsapp.envio_solicitado` | core | `cobranca.eventos` |
| `leitura.imagem_lida` | leitura | `cobranca.eventos` |
| `leitura.aviso_pix_lido` | leitura | `cobranca.eventos` |
| `conversa.mensagem_recebida` | cobrança | `core.eventos` |
| `conversa.mensagem_enviada` | cobrança | `core.eventos` |
| `conversa.precisa_resposta` | cobrança | `core.eventos` |
| `whatsapp.conexao_atualizada` | cobrança | `core.eventos` |
| `alerta.criado` | cobrança | `core.eventos` |
| `alerta.atualizado` | cobrança | `core.eventos` |
| `painel.mudou` | cobrança | `core.eventos` |
| `motorista.situacao_mudou` | cobrança | `core.eventos` |
| `leitura.imagem_solicitada` | cobrança | `leitura.pedidos` |

## Falha no consumidor

Vale para todo consumidor:

1. Processou com sucesso: confirma a mensagem (`ack`).
2. Deu erro: grava log com o `id`, o `evento` e o tipo do erro, e devolve a mensagem com `reject` e `requeue`. Não usa `nack`, porque no RabbitMQ 4.3 o `nack` não conta como falha.
3. A fila segura a mensagem devolvida por um tempo crescente: 1 s, 2 s, 3 s… até 30 s. São os argumentos `x-delayed-retry-*` das filas.
4. Depois de 20 falhas, o RabbitMQ descarta a mensagem (limite padrão do RabbitMQ 4).

Assim, uma queda curta do banco não perde evento, e uma mensagem com defeito não trava a fila nem fica girando sem parar.

### Mensagem repetida

A entrega é "pelo menos uma vez": a mesma mensagem pode chegar duas vezes. Por isso todo consumidor ignora um `id` que já processou.

A exceção é o serviço de leitura, que não tem banco para guardar os `id`s. Lá a repetição é absorvida de outro jeito:

- `leitura.imagem_solicitada` repetido: a pendência da cobrança absorve (T38).
- `leitura.aviso_pix_lido` repetido: o `Message-ID` do e-mail absorve (T40).

## Eventos

### Core → cobrança (`cobranca.eventos`)

#### `locadora.excluida`

- **Para que serve:** avisa a cobrança que a locadora foi excluída, para ela apagar os dados dessa locadora e a instância de WhatsApp dela.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| (nenhum) | objeto vazio | `dados` vai como `{}`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d01",
  "evento": "locadora.excluida",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3301",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-19T12:00:00Z",
  "dados": {}
}
```

#### `motorista.salvo`

- **Para que serve:** o motorista foi cadastrado ou teve nome e telefone alterados.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `motoristaId` | string (uuid) | Motorista salvo. |
| `nome` | string | Nome completo. |
| `telefone` | string | Só dígitos com DDI. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d02",
  "evento": "motorista.salvo",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3302",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-19T12:05:00Z",
  "dados": {
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "nome": "Carlos Oliveira",
    "telefone": "5511987654321"
  }
}
```

#### `motorista.anonimizado`

- **Para que serve:** o motorista pediu a exclusão dos dados pessoais. A cobrança deve apagar ou anonimizar o que tiver dele.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `motoristaId` | string (uuid) | Motorista anonimizado. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d03",
  "evento": "motorista.anonimizado",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3303",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-20T09:30:00Z",
  "dados": {
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56"
  }
}
```

#### `carro.salvo`

- **Para que serve:** o carro foi cadastrado (com os km) ou editado (placa, modelo, rodízio; sem km). Os km atual e da última revisão só vão na criação; numa edição vão `null` e a cobrança não sobrescreve o km.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `carroId` | string (uuid) | Carro salvo. |
| `placa` | string | Placa do carro. |
| `modelo` | string | Modelo do carro. |
| `diaRodizio` | número inteiro | Dia do rodízio: 1 = segunda … 5 = sexta. |
| `novo` | boolean | `true` na criação do carro; `false` numa edição (então `kmAtual` e `kmUltimaRevisao` vão `null`). Não quer dizer zero km. |
| `kmAtual` | número inteiro ou `null` | Quilometragem atual. Inteiro quando `novo` é `true`; senão `null`. |
| `kmUltimaRevisao` | número inteiro ou `null` | Quilometragem da última revisão. Inteiro quando `novo` é `true`; senão `null`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d04",
  "evento": "carro.salvo",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3304",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-19T12:10:00Z",
  "dados": {
    "carroId": "a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11",
    "placa": "ABC1D29",
    "modelo": "Onix 1.0",
    "diaRodizio": 5,
    "novo": true,
    "kmAtual": 0,
    "kmUltimaRevisao": 0
  }
}
```

#### `locacao.iniciada`

- **Para que serve:** uma locação começou. O core pediu o cálculo à cobrança ao salvar a locação e o operador conferiu o pagamento da assinatura. A cobrança registra a caução como entrada da caução e o proporcional como cobrança "assinatura" já paga.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `locacaoId` | string (uuid) | Locação criada. |
| `motoristaId` | string (uuid) | Motorista da locação. |
| `carroId` | string (uuid) | Carro retirado. |
| `plano` | string | `KM_1250`, `KM_1500` ou `LIVRE`. |
| `precoSemanal` | número com 2 casas | Preço semanal do plano escolhido. |
| `precos` | objeto | Preço semanal de cada plano: `km1250`, `km1500` e `livre`, com 2 casas. |
| `semanasCaucao` | número | Quantas semanas de caução. Ex.: `1.0`, `1.5`. |
| `valorCaucao` | número com 2 casas | Caução paga na assinatura (preço semanal × `semanasCaucao`). |
| `valorProporcional` | número com 2 casas | Valor pago pelos dias da semana corrente depois da retirada até domingo, sem o dia de rodízio (preço ÷ 6 × dias; arredondado só no fim, metade para cima). |
| `dataRetirada` | string (data) | Dia da retirada. |
| `kmInicial` | número inteiro | Quilometragem na retirada. |
| `locacaoAnteriorId` | string (uuid) ou `null` | Na troca, a locação que foi encerrada; senão `null`. |
| `operadorId` | string (uuid) | Operador que criou a locação e conferiu o pagamento. |
| `operadorNome` | string | Nome do operador. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d05",
  "evento": "locacao.iniciada",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3305",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-21T17:32:05Z",
  "dados": {
    "locacaoId": "c9d1e2f3-0a4b-4c5d-8e6f-7a8b9c0d1e2f",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "carroId": "a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11",
    "plano": "KM_1250",
    "precoSemanal": 600.00,
    "precos": { "km1250": 600.00, "km1500": 700.00, "livre": 800.00 },
    "semanasCaucao": 1.0,
    "valorCaucao": 600.00,
    "valorProporcional": 300.00,
    "dataRetirada": "2026-10-21",
    "kmInicial": 45210,
    "locacaoAnteriorId": null,
    "operadorId": "d2e3f4a5-1b2c-4d3e-9f80-a1b2c3d4e5f6",
    "operadorNome": "Ana Lima"
  }
}
```

Observação: a retirada é numa quarta e o rodízio do carro é na sexta (`diaRodizio: 5`). Conta do proporcional: quinta + sábado + domingo = 3 dias × R$ 100,00 (R$ 600,00 ÷ 6) = R$ 300,00. Caução de 1 semana = R$ 600,00. Total pago na assinatura: R$ 900,00.

#### `locacao.encerrada`

- **Para que serve:** a locação terminou por devolução ou por troca de carro.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `locacaoId` | string (uuid) | Locação encerrada. |
| `dataDevolucao` | string (data) | Dia da devolução. |
| `kmFinal` | número inteiro | Quilometragem na devolução. |
| `motivo` | string | `DEVOLUCAO` ou `TROCA`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d06",
  "evento": "locacao.encerrada",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3306",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-28T15:00:00Z",
  "dados": {
    "locacaoId": "c9d1e2f3-0a4b-4c5d-8e6f-7a8b9c0d1e2f",
    "dataDevolucao": "2026-10-28",
    "kmFinal": 46010,
    "motivo": "DEVOLUCAO"
  }
}
```

#### `whatsapp.envio_solicitado`

- **Para que serve:** o operador pediu para enviar uma mensagem de WhatsApp. A cobrança envia.
- **Publica:** core.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `mensagemId` | string (uuid) | Id da mensagem a enviar. |
| `telefone` | string | Destinatário, só dígitos com DDI. |
| `texto` | string ou `null` | Texto da mensagem. |
| `arquivoId` | string (uuid) ou `null` | Arquivo anexado, se houver. |
| `operadorId` | string (uuid) | Operador que pediu o envio. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d07",
  "evento": "whatsapp.envio_solicitado",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3307",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-22T13:00:00Z",
  "dados": {
    "mensagemId": "e5f6a7b8-3c4d-4e5f-8a9b-0c1d2e3f4a5b",
    "telefone": "5511987654321",
    "texto": "Olá! Sua semana vence na sexta.",
    "arquivoId": null,
    "operadorId": "d2e3f4a5-1b2c-4d3e-9f80-a1b2c3d4e5f6"
  }
}
```

### Cobrança → core (`core.eventos`)

#### `conversa.mensagem_recebida`

- **Para que serve:** chegou uma mensagem de WhatsApp de um motorista ou de um número desconhecido.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `whatsappId` | string | Id da mensagem no WhatsApp. |
| `telefone` | string | Remetente, só dígitos com DDI. |
| `motoristaId` | string (uuid) ou `null` | Motorista, se o telefone for de um cadastrado. |
| `texto` | string ou `null` | Texto da mensagem. |
| `arquivoId` | string (uuid) ou `null` | Arquivo recebido, se houver. |
| `recebidaEm` | string (data e hora UTC) | Quando a mensagem chegou. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d08",
  "evento": "conversa.mensagem_recebida",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3308",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-22T14:10:00Z",
  "dados": {
    "whatsappId": "3EB0C767D26A",
    "telefone": "5511987654321",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "texto": "Paguei o Pix agora",
    "arquivoId": null,
    "recebidaEm": "2026-10-22T14:10:00Z"
  }
}
```

#### `conversa.mensagem_enviada`

- **Para que serve:** uma mensagem foi enviada (pelo bot ou por um operador) ou falhou ao ser enviada.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `mensagemId` | string (uuid) | Id da mensagem enviada. |
| `autor` | string | `BOT` ou `OPERADOR`. |
| `telefone` | string | Destinatário, só dígitos com DDI. |
| `motoristaId` | string (uuid) ou `null` | Motorista, se houver. |
| `texto` | string ou `null` | Texto enviado. |
| `arquivoId` | string (uuid) ou `null` | Arquivo enviado, se houver. |
| `situacao` | string | `ENVIADA` ou `FALHOU`. |
| `enviadaEm` | string (data e hora UTC) | Quando o envio aconteceu. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d09",
  "evento": "conversa.mensagem_enviada",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3307",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-22T13:00:04Z",
  "dados": {
    "mensagemId": "e5f6a7b8-3c4d-4e5f-8a9b-0c1d2e3f4a5b",
    "autor": "OPERADOR",
    "telefone": "5511987654321",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "texto": "Olá! Sua semana vence na sexta.",
    "arquivoId": null,
    "situacao": "ENVIADA",
    "enviadaEm": "2026-10-22T13:00:04Z"
  }
}
```

#### `conversa.precisa_resposta`

- **Para que serve:** uma mensagem de motorista ficou sem resposta e precisa de um operador.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `telefone` | string | Telefone do motorista, só dígitos com DDI. |
| `motoristaId` | string (uuid) ou `null` | Motorista, se houver. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d10",
  "evento": "conversa.precisa_resposta",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3310",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-22T14:40:00Z",
  "dados": {
    "telefone": "5511987654321",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56"
  }
}
```

#### `whatsapp.conexao_atualizada`

- **Para que serve:** mudou a situação da conexão do WhatsApp. Quando aguarda QR Code, o core mostra o QR ao operador.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `situacao` | string | `DESCONECTADO`, `AGUARDANDO_QR` ou `CONECTADO`. |
| `qrCode` | string (data URL PNG) ou `null` | QR Code em imagem, só quando `AGUARDANDO_QR`; senão `null`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d11",
  "evento": "whatsapp.conexao_atualizada",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3311",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-19T11:00:00Z",
  "dados": {
    "situacao": "CONECTADO",
    "qrCode": null
  }
}
```

#### `alerta.criado` e `alerta.atualizado`

- **Para que servem:** um alerta para o operador foi aberto (`criado`) ou mudou de situação, por exemplo, foi tratado (`atualizado`). Os dois têm o mesmo formato de `dados`.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `alertaId` | string (uuid) | Alerta. |
| `tipo` | string | Um dos tipos da lista abaixo. |
| `motoristaId` | string (uuid) ou `null` | Motorista, se houver. |
| `carroId` | string (uuid) ou `null` | Carro, se houver. |
| `detalhe` | string | Texto curto do alerta. No `CONFERIR_PIX`: `"Conferir Pix: <nome> · R$600 · <hora>h"`. |
| `criadoEm` | string (data e hora UTC) | Quando o alerta foi criado. |
| `tratado` | boolean | `true` se o operador já tratou. |
| `tratadoPor` | string ou `null` | Nome de quem tratou. |
| `tratadoEm` | string (data e hora UTC) ou `null` | Quando foi tratado. |

Tipos de alerta: `CONFERIR_PIX`, `SEMANA_NAO_PAGA`, `HODOMETRO_NAO_ENVIADO`, `MULTA_NAO_PAGA`, `KM_EXCEDIDO`, `LEITURA_SUSPEITA`, `FOTO_ILEGIVEL`, `MENSAGEM_PARA_RESPONDER`, `REVISAO_PROXIMA`, `REVISAO_VENCIDA`, `DEVOLVER_CAUCAO`, `COBRAR_SALDO_DEVEDOR`.

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d12",
  "evento": "alerta.criado",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3312",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-23T18:05:00Z",
  "dados": {
    "alertaId": "f7a8b9c0-4d5e-4f6a-9b1c-2d3e4f5a6b7c",
    "tipo": "CONFERIR_PIX",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "carroId": "a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11",
    "detalhe": "Conferir Pix: Carlos Oliveira · R$600 · 15h",
    "criadoEm": "2026-10-23T18:05:00Z",
    "tratado": false,
    "tratadoPor": null,
    "tratadoEm": null
  }
}
```

Exemplo de `alerta.atualizado`, depois que o operador tratou o mesmo alerta:

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d18",
  "evento": "alerta.atualizado",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3318",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-23T18:30:00Z",
  "dados": {
    "alertaId": "f7a8b9c0-4d5e-4f6a-9b1c-2d3e4f5a6b7c",
    "tipo": "CONFERIR_PIX",
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56",
    "carroId": "a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11",
    "detalhe": "Conferir Pix: Carlos Oliveira · R$600 · 15h",
    "criadoEm": "2026-10-23T18:05:00Z",
    "tratado": true,
    "tratadoPor": "Ana Lima",
    "tratadoEm": "2026-10-23T18:30:00Z"
  }
}
```

#### `painel.mudou`

- **Para que serve:** algo mudou no painel do operador e a tela deve ser atualizada. Não leva dados: a tela busca o que precisa.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| (nenhum) | objeto vazio | `dados` vai como `{}`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d13",
  "evento": "painel.mudou",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3313",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-23T18:05:01Z",
  "dados": {}
}
```

#### `motorista.situacao_mudou`

- **Para que serve:** a situação financeira do motorista mudou (ex.: passou a dever). O core atualiza a tela e a lista de motoristas.
- **Publica:** cobrança.
- **Fila:** `core.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `motoristaId` | string (uuid) | Motorista afetado. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d14",
  "evento": "motorista.situacao_mudou",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3314",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-23T18:06:00Z",
  "dados": {
    "motoristaId": "b1a4d2e8-5c3f-4e6a-9d7b-2f8e1c0a4b56"
  }
}
```

### Cobrança → leitura (`leitura.pedidos`)

#### `leitura.imagem_solicitada`

- **Para que serve:** pede ao serviço de leitura que leia uma imagem (hodômetro ou comprovante de Pix).
- **Publica:** cobrança.
- **Fila:** `leitura.pedidos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `arquivoId` | string (uuid) | Imagem a ler. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d15",
  "evento": "leitura.imagem_solicitada",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3315",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-21T17:40:00Z",
  "dados": {
    "arquivoId": "0a9b8c7d-6e5f-4a3b-8c2d-1e0f9a8b7c6d"
  }
}
```

### Leitura → cobrança (`cobranca.eventos`)

#### `leitura.imagem_lida`

- **Para que serve:** o resultado da leitura de uma imagem. Se a leitura falhou por erro do sistema, `situacao` vem como `FALHA_SISTEMA`.
- **Publica:** leitura.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `arquivoId` | string (uuid) | Imagem lida. |
| `situacao` | string | `LIDA` ou `FALHA_SISTEMA`. |
| `tipo` | string ou `null` | `HODOMETRO`, `COMPROVANTE` ou `OUTRA`; `null` na falha. |
| `confianca` | string ou `null` | `ALTA` ou `BAIXA`; `null` na falha. |
| `km` | número inteiro ou `null` | Quilometragem lida no hodômetro. `null` quando não é hodômetro (ex.: comprovante) e na `FALHA_SISTEMA`. |
| `valor` | número com 2 casas ou `null` | Valor lido no comprovante. `null` quando não é comprovante (ex.: hodômetro) e na `FALHA_SISTEMA`. |
| `data` | string (data) ou `null` | Data lida no comprovante. `null` quando não é comprovante e na `FALHA_SISTEMA`. |
| `horario` | string (`"HH:mm:ss"`) ou `null` | Horário lido no comprovante, horário de Brasília. `null` quando não é comprovante e na `FALHA_SISTEMA`. |
| `pagador` | string ou `null` | Nome de quem pagou, como aparece no comprovante. `null` quando não é comprovante, quando o comprovante não traz o nome e na `FALHA_SISTEMA`. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d16",
  "evento": "leitura.imagem_lida",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3315",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-21T17:42:10Z",
  "dados": {
    "arquivoId": "0a9b8c7d-6e5f-4a3b-8c2d-1e0f9a8b7c6d",
    "situacao": "LIDA",
    "tipo": "COMPROVANTE",
    "confianca": "ALTA",
    "km": null,
    "valor": 600.00,
    "data": "2026-10-21",
    "horario": "14:32:05",
    "pagador": "Carlos Oliveira"
  }
}
```

#### `leitura.aviso_pix_lido`

- **Para que serve:** a leitura achou um aviso de Pix recebido por e-mail. A cobrança confere se o valor bate com a semana em aberto.
- **Publica:** leitura.
- **Fila:** `cobranca.eventos`.

| Campo em `dados` | Tipo JSON | Descrição |
|---|---|---|
| `messageId` | string | `Message-ID` do e-mail. Usado para não processar o mesmo aviso duas vezes. |
| `valor` | número com 2 casas | Valor do Pix. |
| `data` | string (data) | Data do Pix. |
| `horario` | string (`"HH:mm:ss"`) | Horário do Pix, horário de Brasília. |
| `pagador` | string ou `null` | Nome de quem pagou. |

```json
{
  "id": "6b1e0c3a-2d4f-4a7b-9c8e-1f2a3b4c5d17",
  "evento": "leitura.aviso_pix_lido",
  "correlacao": "3f2504e0-4f89-41d3-9a0c-0305e82c3317",
  "locadoraId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
  "ocorridoEm": "2026-10-22T13:16:10Z",
  "dados": {
    "messageId": "<CAJ3x9Qk2w@mail.exemplo.com.br>",
    "valor": 600.00,
    "data": "2026-10-22",
    "horario": "10:15:42",
    "pagador": "Carlos Oliveira"
  }
}
```
