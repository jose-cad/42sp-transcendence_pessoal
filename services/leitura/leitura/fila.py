import json
import logging
import ssl

import pika

from leitura.config import Config

FILA = "leitura.pedidos"

log = logging.getLogger(__name__)


def parametros_conexao(config: Config) -> pika.ConnectionParameters:
    # contexto padrão: confere a cadeia contra a CA do projeto e o nome do servidor
    contexto = ssl.create_default_context(cafile=config.ca_cert)
    return pika.ConnectionParameters(
        host=config.rabbitmq_host,
        port=config.rabbitmq_porta,
        credentials=pika.PlainCredentials(config.rabbitmq_usuario, config.rabbitmq_senha),
        ssl_options=pika.SSLOptions(contexto, server_hostname=config.rabbitmq_host),
    )


def tratar_mensagem(corpo: bytes) -> None:
    envelope = json.loads(corpo)
    # só ids: o campo "dados" pode ter dado pessoal e não vai para o log
    log.info("mensagem recebida evento=%s id=%s correlacao=%s",
             envelope["evento"], envelope["id"], envelope["correlacao"])


def _identificar(corpo: bytes) -> tuple[str, str]:
    # melhor esforço, para o log de erro; nunca levanta exceção
    try:
        envelope = json.loads(corpo)
        return str(envelope["id"]), str(envelope["evento"])
    except Exception:
        return "?", "?"


def consumir(config: Config) -> None:
    conexao = pika.BlockingConnection(parametros_conexao(config))
    try:
        canal = conexao.channel()
        canal.basic_qos(prefetch_count=1)

        def ao_receber(canal, metodo, propriedades, corpo):
            try:
                tratar_mensagem(corpo)
            except Exception as erro:
                id_, evento = _identificar(corpo)
                # só o tipo do erro: a mensagem do erro pode carregar dado pessoal
                log.error("falha ao tratar mensagem evento=%s id=%s erro=%s", evento, id_, type(erro).__name__)
                canal.basic_reject(metodo.delivery_tag, requeue=True)
            else:
                canal.basic_ack(metodo.delivery_tag)

        canal.basic_consume(FILA, ao_receber)
        log.info("consumindo %s", FILA)
        canal.start_consuming()
    finally:
        if conexao.is_open:
            conexao.close()
