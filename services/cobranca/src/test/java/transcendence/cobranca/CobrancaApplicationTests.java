package transcendence.cobranca;

import org.junit.jupiter.api.Test;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.context.annotation.Import;

@Import(TestcontainersConfiguration.class)
@SpringBootTest(properties = "interno.token=x")
class CobrancaApplicationTests {

	@Test
	void contextLoads() {
	}

}
