import json
import logging

from leitura.fila import tratar_mensagem


def test_log_mostra_os_ids_e_nunca_os_dados(caplog):
    envelope = {"id": "6f1c2a7e-0000-4000-8000-000000000001", "evento": "leitura.imagem_solicitada",
                "correlacao": "6f1c2a7e-0000-4000-8000-000000000002",
                "locadoraId": "6f1c2a7e-0000-4000-8000-000000000003",
                "ocorridoEm": "2026-10-19T12:00:00Z",
                "dados": {"arquivoId": "6f1c2a7e-0000-4000-8000-000000000004", "obs": "CPF 123.456.789-00"}}
    with caplog.at_level(logging.DEBUG):
        tratar_mensagem(json.dumps(envelope).encode())
    assert envelope["id"] in caplog.text and "leitura.imagem_solicitada" in caplog.text
    assert "123.456.789-00" not in caplog.text
