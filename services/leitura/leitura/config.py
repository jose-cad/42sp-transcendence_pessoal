import os
from collections.abc import Mapping
from dataclasses import dataclass, field


@dataclass(frozen=True)
class Config:
    rabbitmq_host: str
    rabbitmq_porta: int
    rabbitmq_usuario: str
    rabbitmq_senha: str = field(repr=False)  # nunca aparece em log nem em traceback
    ca_cert: str


def carregar_config(env: Mapping[str, str] = os.environ) -> Config:
    # variável ausente levanta KeyError com o nome dela
    return Config(
        rabbitmq_host=env["RABBITMQ_HOST"],
        rabbitmq_porta=int(env["RABBITMQ_PORTA"]),
        rabbitmq_usuario=env["RABBITMQ_USUARIO"],
        rabbitmq_senha=env["RABBITMQ_SENHA"],
        ca_cert=env["CA_CERT"],
    )
