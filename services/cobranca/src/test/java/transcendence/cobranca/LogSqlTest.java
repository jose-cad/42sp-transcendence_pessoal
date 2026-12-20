package transcendence.cobranca;

import org.junit.jupiter.api.Test;
import org.slf4j.LoggerFactory;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;

import static org.assertj.core.api.Assertions.assertThat;

@WebMvcTest(properties = {"interno.token=x", "logging.level.root=TRACE"})
class LogSqlTest {

	@Test
	void valoresDoSqlNuncaVaoParaOLog() {
		assertThat(LoggerFactory.getLogger("org.hibernate.orm.jdbc.bind").isTraceEnabled()).isFalse();
	}

}
