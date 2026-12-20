#!/usr/bin/env bash
# Roda uma única vez, na criação do volume do Postgres.
# Cria um banco e um usuário por serviço; um usuário não abre o banco do outro.
set -euo pipefail

for nome in core cobranca evolution; do
  var="POSTGRES_SENHA_${nome^^}"
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname postgres \
    -v usuario="$nome" -v senha="${!var}" <<'SQL'
CREATE ROLE :"usuario" LOGIN PASSWORD :'senha';
CREATE DATABASE :"usuario" OWNER :"usuario";
REVOKE ALL ON DATABASE :"usuario" FROM PUBLIC;
SQL
done
