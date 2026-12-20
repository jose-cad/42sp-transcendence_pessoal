from leitura.config import carregar_config

AMBIENTE = {"RABBITMQ_HOST": "rabbitmq", "RABBITMQ_PORTA": "5671", "RABBITMQ_USUARIO": "frota",
            "RABBITMQ_SENHA": "s3nh4-de-teste", "CA_CERT": "/certs/ca.crt"}


def test_carregar_config_le_as_variaveis():
    config = carregar_config(AMBIENTE)
    assert config.rabbitmq_host == "rabbitmq" and config.rabbitmq_porta == 5671


def test_repr_nao_mostra_a_senha():
    assert "s3nh4-de-teste" not in repr(carregar_config(AMBIENTE))
