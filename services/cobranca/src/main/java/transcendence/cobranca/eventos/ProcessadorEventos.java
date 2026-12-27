package transcendence.cobranca.eventos;

import jakarta.persistence.EntityManager;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;

// Trata um evento recebido do RabbitMQ no máximo uma vez: o id entra em eventos_processados
// na mesma transação do tratamento, então falha no meio desfaz tudo e a repetição reprocessa.
@Component
public class ProcessadorEventos {

	private static final Logger log = LoggerFactory.getLogger(ProcessadorEventos.class);

	private final EntityManager em;

	public ProcessadorEventos(EntityManager em) {
		this.em = em;
	}

	// true = processou agora; false = o id já tinha sido processado.
	@Transactional
	public boolean processar(Envelope envelope) {
		int linhas = em.createNativeQuery(
				"INSERT INTO eventos_processados (id, processado_em) VALUES (:id, now()) ON CONFLICT (id) DO NOTHING")
				.setParameter("id", envelope.id())
				.executeUpdate();
		if (linhas == 0) {
			return false;
		}

		switch (envelope.evento()) {
			// as próximas tarefas acrescentam os case aqui
			default -> log.info("Evento sem tratamento {} {}", envelope.evento(), envelope.id());
		}
		return true;
	}

}
