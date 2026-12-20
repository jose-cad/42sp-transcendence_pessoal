import logging

from leitura.config import carregar_config
from leitura.fila import consumir

logging.basicConfig(level=logging.INFO)
# o pika loga IP e porta da conexão em INFO; só avisos e erros dele interessam
logging.getLogger("pika").setLevel(logging.WARNING)
consumir(carregar_config())
