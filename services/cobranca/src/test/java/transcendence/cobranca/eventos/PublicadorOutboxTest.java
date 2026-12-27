package transcendence.cobranca.eventos;

import java.time.Instant;
import java.time.temporal.ChronoUnit;
import java.util.Map;
import java.util.UUID;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.amqp.core.Message;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.context.annotation.Import;
import org.springframework.transaction.PlatformTransactionManager;
import org.springframework.transaction.support.TransactionTemplate;
import transcendence.cobranca.TestcontainersConfiguration;

import static java.util.concurrent.TimeUnit.SECONDS;
import static org.assertj.core.api.Assertions.assertThat;
import static org.awaitility.Awaitility.await;

@SpringBootTest(webEnvironment = SpringBootTest.WebEnvironment.NONE,
		properties = {"interno.token=x", "spring.task.scheduling.enabled=true"})
@Import(TestcontainersConfiguration.class)
class PublicadorOutboxTest {

	@Autowired
	Outbox outbox;

	@Autowired
	OutboxRepositorio repositorio;

	@Autowired
	RabbitTemplate rabbitTemplate;

	@Autowired
	PlatformTransactionManager gerenteTransacao;

	TransactionTemplate tx;

	// o publicador para no primeiro evento que falha: cada teste começa com a outbox vazia
	@BeforeEach
	void limpar() {
		tx = new TransactionTemplate(gerenteTransacao);
		repositorio.deleteAll();
	}

	private UUID gravarPendente(String evento) {
		tx.executeWithoutResult(s -> outbox.publicar(evento, UUID.randomUUID(), Map.of("x", 1), UUID.randomUUID()));
		return repositorio.findAll().get(0).getId();
	}

	@Test
	void publicaOPendenteEMarcaEnviado() {
		UUID id = gravarPendente("teste.evento");

		Message[] recebida = new Message[1];
		await().atMost(10, SECONDS).until(() -> (recebida[0] = rabbitTemplate.receive("teste.saida")) != null);

		assertThat(recebida[0].getMessageProperties().getMessageId()).isEqualTo(id.toString());
		assertThat(recebida[0].getMessageProperties().getContentType()).isEqualTo("application/json");
		await().atMost(10, SECONDS)
				.untilAsserted(() -> assertThat(repositorio.findById(id).orElseThrow().getEnviadoEm()).isNotNull());
	}

	@Test
	void eventoSemFilaLigadaContinuaPendente() throws InterruptedException {
		UUID id = gravarPendente("sem.fila");

		Thread.sleep(3000);

		assertThat(repositorio.findById(id).orElseThrow().getEnviadoEm()).isNull();
	}

	@Test
	void linhaEnviadaHaMaisDeUmDiaEApagada() {
		Instant agora = Instant.now();
		UUID antiga = gravarEnviada(agora.minus(25, ChronoUnit.HOURS));
		UUID recente = gravarEnviada(agora.minus(1, ChronoUnit.HOURS));

		await().atMost(10, SECONDS).until(() -> repositorio.findById(antiga).isEmpty());
		assertThat(repositorio.findById(recente)).isPresent();
	}

	private UUID gravarEnviada(Instant enviadoEm) {
		UUID id = UUID.randomUUID();
		EventoOutbox linha = new EventoOutbox(id, "teste.evento",
				"{\"id\":\"" + id + "\",\"evento\":\"teste.evento\"}", enviadoEm);
		linha.setEnviadoEm(enviadoEm);
		repositorio.save(linha);
		return id;
	}

}
