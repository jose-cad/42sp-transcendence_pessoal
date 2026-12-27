package transcendence.cobranca.eventos;

import java.time.Instant;
import java.util.UUID;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.data.jpa.test.autoconfigure.DataJpaTest;
import org.springframework.boot.jdbc.test.autoconfigure.AutoConfigureTestDatabase;
import org.springframework.context.annotation.Import;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.transaction.annotation.Propagation;
import org.springframework.transaction.annotation.Transactional;
import tools.jackson.databind.node.JsonNodeFactory;
import transcendence.cobranca.TestcontainersConfiguration;

import static org.assertj.core.api.Assertions.assertThat;

@DataJpaTest
@AutoConfigureTestDatabase(replace = AutoConfigureTestDatabase.Replace.NONE)
@Import({TestcontainersConfiguration.class, ProcessadorEventos.class})
@Transactional(propagation = Propagation.NOT_SUPPORTED)
class ProcessadorEventosTest {

	@Autowired
	ProcessadorEventos processador;

	@Autowired
	JdbcTemplate jdbc;

	@BeforeEach
	void limpar() {
		jdbc.update("DELETE FROM eventos_processados");
	}

	@Test
	void eventoRepetidoEProcessadoUmaVezSo() {
		Envelope envelope = new Envelope(UUID.randomUUID(), "teste.evento", UUID.randomUUID(), UUID.randomUUID(),
				Instant.now(), JsonNodeFactory.instance.objectNode());

		assertThat(processador.processar(envelope)).isTrue();
		assertThat(processador.processar(envelope)).isFalse();

		Integer linhas = jdbc.queryForObject("SELECT count(*) FROM eventos_processados WHERE id = ?", Integer.class,
				envelope.id());
		assertThat(linhas).isEqualTo(1);
	}

}
