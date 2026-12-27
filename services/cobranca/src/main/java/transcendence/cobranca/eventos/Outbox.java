package transcendence.cobranca.eventos;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.UUID;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Propagation;
import org.springframework.transaction.annotation.Transactional;

// Grava o evento na outbox. Só funciona dentro da transação de quem muda o dado:
// se ela desfaz, o evento some junto.
@Component
public class Outbox {

	private final OutboxRepositorio repositorio;

	public Outbox(OutboxRepositorio repositorio) {
		this.repositorio = repositorio;
	}

	@Transactional(propagation = Propagation.MANDATORY)
	public void publicar(String evento, UUID locadoraId, Object dados, UUID correlacao) {
		Instant agora = Instant.now().truncatedTo(ChronoUnit.MILLIS);
		Envelope envelope = new Envelope(UUID.randomUUID(), evento, correlacao, locadoraId, agora,
				Envelope.MAPPER.valueToTree(dados));
		repositorio.save(new EventoOutbox(envelope.id(), evento, Envelope.MAPPER.writeValueAsString(envelope), agora));
	}

}
