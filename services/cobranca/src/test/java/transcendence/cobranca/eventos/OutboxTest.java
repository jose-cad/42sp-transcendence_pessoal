package transcendence.cobranca.eventos;

import java.util.Map;
import java.util.UUID;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.data.jpa.test.autoconfigure.DataJpaTest;
import org.springframework.boot.jdbc.test.autoconfigure.AutoConfigureTestDatabase;
import org.springframework.context.annotation.Import;
import org.springframework.transaction.IllegalTransactionStateException;
import org.springframework.transaction.PlatformTransactionManager;
import org.springframework.transaction.annotation.Propagation;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.transaction.support.TransactionTemplate;
import tools.jackson.databind.JsonNode;
import transcendence.cobranca.TestcontainersConfiguration;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

// o teste controla as transações com o TransactionTemplate
@DataJpaTest
@AutoConfigureTestDatabase(replace = AutoConfigureTestDatabase.Replace.NONE)
@Import({TestcontainersConfiguration.class, Outbox.class})
@Transactional(propagation = Propagation.NOT_SUPPORTED)
class OutboxTest {

	@Autowired
	Outbox outbox;

	@Autowired
	OutboxRepositorio repositorio;

	@Autowired
	PlatformTransactionManager gerenteTransacao;

	TransactionTemplate tx;

	final UUID locadoraId = UUID.randomUUID();

	final UUID correlacao = UUID.randomUUID();

	@BeforeEach
	void limpar() {
		tx = new TransactionTemplate(gerenteTransacao);
		repositorio.deleteAll();
	}

	@Test
	void rollbackNaoDeixaEventoNaOutbox() {
		tx.executeWithoutResult(s -> {
			outbox.publicar("teste.evento", locadoraId, Map.of("x", 1), correlacao);
			s.setRollbackOnly();
		});

		assertThat(repositorio.count()).isZero();
	}

	@Test
	void commitGravaOEnvelopeDoContrato() {
		tx.executeWithoutResult(s -> outbox.publicar("teste.evento", locadoraId, Map.of("x", 1), correlacao));

		assertThat(repositorio.count()).isEqualTo(1);
		EventoOutbox linha = repositorio.findAll().get(0);
		assertThat(linha.getEvento()).isEqualTo("teste.evento");
		assertThat(linha.getEnviadoEm()).isNull();

		JsonNode envelope = Envelope.MAPPER.readTree(linha.getEnvelope());
		assertThat(envelope.get("id").asString()).isEqualTo(linha.getId().toString());
		assertThat(envelope.get("evento").asString()).isEqualTo("teste.evento");
		assertThat(envelope.get("correlacao").asString()).isEqualTo(correlacao.toString());
		assertThat(envelope.get("locadoraId").asString()).isEqualTo(locadoraId.toString());
		assertThat(envelope.get("ocorridoEm").asString()).endsWith("Z");
		assertThat(envelope.get("dados").get("x").asInt()).isEqualTo(1);
	}

	@Test
	void foraDeTransacaoLanca() {
		assertThatThrownBy(() -> outbox.publicar("teste.evento", locadoraId, Map.of(), correlacao))
				.isInstanceOf(IllegalTransactionStateException.class);
	}

}
