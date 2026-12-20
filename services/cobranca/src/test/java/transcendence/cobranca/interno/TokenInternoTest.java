package transcendence.cobranca.interno;

import java.net.URI;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.test.web.servlet.MockMvc;

import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.content;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@WebMvcTest(properties = "interno.token=segredo-de-teste")
class TokenInternoTest {

	@Autowired
	MockMvc mvc;

	@Test
	void saudeComTokenCertoResponde200() throws Exception {
		mvc.perform(get("/interno/saude").header("X-Interno-Token", "segredo-de-teste"))
				.andExpect(status().isOk())
				.andExpect(jsonPath("$.status").value("ok"));
	}

	@Test
	void saudeSemTokenResponde401() throws Exception {
		mvc.perform(get("/interno/saude"))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

	@Test
	void saudeComTokenErradoResponde401() throws Exception {
		mvc.perform(get("/interno/saude").header("X-Interno-Token", "outro"))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

	// o Spring decodifica %69 e ignora ;x=1 ao casar a rota: o filtro não pode olhar o caminho bruto
	@Test
	void caminhoCodificadoSemTokenResponde401() throws Exception {
		mvc.perform(get(URI.create("/%69nterno/saude")))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

	@Test
	void caminhoComParametroDeCaminhoSemTokenResponde401() throws Exception {
		mvc.perform(get(URI.create("/interno;x=1/saude")))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

	@Test
	void caminhoForaDeInternoSemTokenResponde401() throws Exception {
		mvc.perform(get("/qualquer"))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

}
