package transcendence.cobranca.calculos;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.webmvc.test.autoconfigure.WebMvcTest;
import org.springframework.http.MediaType;
import org.springframework.test.web.servlet.MockMvc;

import static org.hamcrest.Matchers.containsString;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.content;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@WebMvcTest(controllers = CalculosControlador.class, properties = "interno.token=segredo-de-teste")
class CalculosControladorTest {

	private static final String EXEMPLO_DA_SPEC = """
			{"precoSemanal":600.00,"semanasCaucao":1,"dataRetirada":"2026-10-21","diaRodizio":5}""";

	@Autowired
	MockMvc mvc;

	// confere o texto: o core recebe o dinheiro com as duas casas
	@Test
	void respondeOCalculoComToken() throws Exception {
		mvc.perform(post("/interno/calculos/assinatura").header("X-Interno-Token", "segredo-de-teste")
						.contentType(MediaType.APPLICATION_JSON).content(EXEMPLO_DA_SPEC))
				.andExpect(status().isOk())
				.andExpect(content().string(containsString("\"diasProporcionais\":3")))
				.andExpect(content().string(containsString("\"total\":900.00")));
	}

	@Test
	void semTokenResponde401() throws Exception {
		mvc.perform(post("/interno/calculos/assinatura")
						.contentType(MediaType.APPLICATION_JSON).content(EXEMPLO_DA_SPEC))
				.andExpect(status().isUnauthorized())
				.andExpect(content().string(""));
	}

	@ParameterizedTest
	@ValueSource(strings = {"0.5", "1.25", "4.5", "null"})
	void semanasDeCaucaoForaDaRegraResponde400(String semanas) throws Exception {
		recusa("""
				{"precoSemanal":600.00,"semanasCaucao":%s,"dataRetirada":"2026-10-21","diaRodizio":5}"""
				.formatted(semanas));
	}

	@ParameterizedTest
	@ValueSource(strings = {"0", "-600", "600.001", "100000", "null"})
	void precoInvalidoResponde400(String preco) throws Exception {
		recusa("""
				{"precoSemanal":%s,"semanasCaucao":1,"dataRetirada":"2026-10-21","diaRodizio":5}"""
				.formatted(preco));
	}

	@ParameterizedTest
	@ValueSource(strings = {"0", "6"})
	void rodizioForaDosDiasUteisResponde400(String rodizio) throws Exception {
		recusa("""
				{"precoSemanal":600.00,"semanasCaucao":1,"dataRetirada":"2026-10-21","diaRodizio":%s}"""
				.formatted(rodizio));
	}

	@Test
	void semDataDeRetiradaResponde400() throws Exception {
		recusa("""
				{"precoSemanal":600.00,"semanasCaucao":1,"diaRodizio":5}""");
	}

	private void recusa(String corpo) throws Exception {
		mvc.perform(post("/interno/calculos/assinatura").header("X-Interno-Token", "segredo-de-teste")
						.contentType(MediaType.APPLICATION_JSON).content(corpo))
				.andExpect(status().isBadRequest());
	}

}
