package transcendence.cobranca.eventos;

import com.rabbitmq.client.Channel;
import java.io.IOException;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.rabbit.annotation.RabbitListener;
import org.springframework.stereotype.Component;

// Consome a fila cobranca.eventos. Ack só depois de processar; erro devolve a mensagem com reject + requeue
// (regra de falha em docs/eventos.md). Nunca usa nack e nunca loga o conteúdo da mensagem.
@Component
public class ConsumidorEventos {

	private static final Logger log = LoggerFactory.getLogger(ConsumidorEventos.class);

	private final ProcessadorEventos processador;

	public ConsumidorEventos(ProcessadorEventos processador) {
		this.processador = processador;
	}

	// ackMode MANUAL de propósito: no automático o Spring devolve com nack, que no RabbitMQ 4.3 não conta como falha
	@RabbitListener(queues = "cobranca.eventos", ackMode = "MANUAL")
	public void receber(Message mensagem, Channel canal) {
		long tag = mensagem.getMessageProperties().getDeliveryTag();
		try {
			Envelope envelope = Envelope.MAPPER.readValue(mensagem.getBody(), Envelope.class);
			processador.processar(envelope);
			canal.basicAck(tag, false);
		}
		catch (Exception e) {
			// id e evento vêm das propriedades da mensagem, nunca do corpo
			log.error("Falha ao processar {} {}: {}", mensagem.getMessageProperties().getReceivedRoutingKey(),
					mensagem.getMessageProperties().getMessageId(), e.getClass().getSimpleName());
			try {
				canal.basicReject(tag, true);
			}
			catch (IOException r) {
				// sem o reject o RabbitMQ devolve a mensagem quando o canal fecha
				log.error("Falha ao devolver {} {}: {}", mensagem.getMessageProperties().getReceivedRoutingKey(),
						mensagem.getMessageProperties().getMessageId(), r.getClass().getSimpleName());
			}
		}
	}

}
