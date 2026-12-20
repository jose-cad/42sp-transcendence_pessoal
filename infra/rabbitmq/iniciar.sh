#!/bin/sh
# Põe a senha do .env no arquivo de definições e inicia o RabbitMQ.
set -eu

case $RABBITMQ_SENHA in
  ''|*[!0-9a-f]*) echo "RABBITMQ_SENHA deve ser hexadecimal (openssl rand -hex 24)" >&2; exit 1;;
esac

umask 077
sed "s/__RABBITMQ_SENHA__/${RABBITMQ_SENHA}/" /etc/rabbitmq/definicoes.modelo.json > /etc/rabbitmq/definicoes.json
chown rabbitmq:rabbitmq /etc/rabbitmq/definicoes.json
chmod 600 /etc/rabbitmq/definicoes.json

exec docker-entrypoint.sh rabbitmq-server
