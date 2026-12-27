package transcendence.cobranca.eventos;

import java.time.Instant;
import java.util.UUID;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;

// Envelope do contrato (docs/eventos.md). Serializado em camelCase; ocorridoEm em UTC, terminando em Z.
public record Envelope(UUID id, String evento, UUID correlacao, UUID locadoraId, Instant ocorridoEm, JsonNode dados) {

	public static final JsonMapper MAPPER = JsonMapper.builder().build();

}
