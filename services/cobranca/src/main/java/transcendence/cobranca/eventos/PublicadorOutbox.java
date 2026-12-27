package transcendence.cobranca.eventos;

import java.time.Instant;
import java.util.List;
import java.util.concurrent.TimeUnit;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.core.MessageBuilder;
import org.springframework.amqp.core.MessageDeliveryMode;
import org.springframework.amqp.rabbit.connection.CorrelationData;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;
import tools.jackson.databind.JsonNode;

// Envia ao RabbitMQ os eventos gravados na outbox, na ordem em que foram criados.
@Component
public class PublicadorOutbox {

	private static final Logger log = LoggerFactory.getLogger(PublicadorOutbox.class);

	private final OutboxRepositorio repositorio;
	private final RabbitTemplate rabbitTemplate;

	public PublicadorOutbox(OutboxRepositorio repositorio, RabbitTemplate rabbitTemplate) {
		this.repositorio = repositorio;
		this.rabbitTemplate = rabbitTemplate;
	}

	// Publica até 100 pendentes. Na primeira falha para o ciclo, para manter a ordem;
	// o evento que falhou continua pendente e é tentado de novo no ciclo seguinte.
	@Scheduled(fixedDelay = 1000)
	public void publicarPendentes() {
		List<EventoOutbox> pendentes = repositorio.findTop100ByEnviadoEmIsNullOrderByCriadoEmAsc();
		for (EventoOutbox evento : pendentes) {
			try {
				publicar(evento);
				// só depois da confirmação
				evento.setEnviadoEm(Instant.now());
				repositorio.save(evento);
			}
			catch (Exception e) {
				if (e instanceof InterruptedException) {
					Thread.currentThread().interrupt();
				}
				log.error("Falha ao publicar {} {}: {}", evento.getEvento(), evento.getId(), e.getClass().getSimpleName());
				break;
			}
		}
		repositorio.apagarEnviadosHaMaisDeUmDia();
	}

	private void publicar(EventoOutbox evento) throws Exception {
		JsonNode envelope = Envelope.MAPPER.readTree(evento.getEnvelope());
		Message mensagem = MessageBuilder.withBody(evento.getEnvelope().getBytes(java.nio.charset.StandardCharsets.UTF_8))
				.setDeliveryMode(MessageDeliveryMode.PERSISTENT)
				.setMessageId(evento.getId().toString())
				.setCorrelationId(envelope.get("correlacao").asString())
				.setContentType("application/json")
				.build();
		CorrelationData correlacao = new CorrelationData(evento.getId().toString());
		rabbitTemplate.send("frota", evento.getEvento(), mensagem, correlacao);

		CorrelationData.Confirm confirmacao = correlacao.getFuture().get(5, TimeUnit.SECONDS);
		if (!confirmacao.ack()) {
			throw new IllegalStateException("RabbitMQ não confirmou");
		}
		// sem fila ligada, o RabbitMQ devolve a mensagem (mandatory)
		if (correlacao.getReturned() != null) {
			throw new IllegalStateException("RabbitMQ devolveu a mensagem: sem fila ligada");
		}
	}

}
