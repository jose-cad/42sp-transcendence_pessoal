-- Outbox: o evento é gravado junto com a mudança do dado e o PublicadorOutbox o envia depois.
CREATE TABLE outbox (
    id uuid PRIMARY KEY,
    evento text NOT NULL,
    envelope jsonb NOT NULL,
    criado_em timestamptz NOT NULL,
    enviado_em timestamptz
);

-- o publicador lê os pendentes por criado_em
CREATE INDEX ix_outbox_criado_em ON outbox (criado_em) WHERE enviado_em IS NULL;

-- ids de eventos já tratados: o consumidor ignora repetição
CREATE TABLE eventos_processados (
    id uuid PRIMARY KEY,
    processado_em timestamptz NOT NULL
);
