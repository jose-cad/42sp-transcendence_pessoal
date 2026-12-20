package transcendence.cobranca.interno;

import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.test.web.servlet.MockMvc;

import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.content;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@WebMvcTest(properties = "interno.token=")
class TokenVazioTest {

	@Autowired
	MockMvc mvc;

	@Test
	void tokenConfiguradoVazioRecusaMesmoComCabecalhoVazio() throws Exception {
		mvc.perform(get("/interno/saude").header("X-Interno-Token", ""))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

}
