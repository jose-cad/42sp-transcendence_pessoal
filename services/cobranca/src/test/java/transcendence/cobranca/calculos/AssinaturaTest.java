package transcendence.cobranca.calculos;

import java.math.BigDecimal;
import java.time.LocalDate;
import org.junit.jupiter.api.Test;

import static org.assertj.core.api.Assertions.assertThat;

// Outubro de 2026: 19 = segunda, 21 = quarta, 23 = sexta, 24 = sábado, 25 = domingo.
// Rodízio: 1 = segunda ... 5 = sexta.
class AssinaturaTest {

	@Test
	void exemploDaSpec() {
		assertThat(calcular("600.00", "1", "2026-10-21", 5))
				.isEqualTo(esperado("100.00", 3, "300.00", "600.00", "900.00"));
	}

	@Test
	void retiradaNoDomingoNaoCobraProporcional() {
		assertThat(calcular("600.00", "1", "2026-10-25", 5))
				.isEqualTo(esperado("100.00", 0, "0.00", "600.00", "600.00"));
	}

	@Test
	void rodizioNoDiaDaRetiradaNaoDescontaOutroDia() {
		assertThat(calcular("600.00", "1", "2026-10-23", 5))
				.isEqualTo(esperado("100.00", 2, "200.00", "600.00", "800.00"));
	}

	@Test
	void rodizioAntesDaRetiradaNaoDescontaDia() {
		assertThat(calcular("600.00", "1", "2026-10-21", 1))
				.isEqualTo(esperado("100.00", 4, "400.00", "600.00", "1000.00"));
	}

	@Test
	void retiradaNaSegundaCobraCincoDias() {
		assertThat(calcular("600.00", "1", "2026-10-19", 3))
				.isEqualTo(esperado("100.00", 5, "500.00", "600.00", "1100.00"));
	}

	@Test
	void caucaoDeUmaSemanaEMeia() {
		assertThat(calcular("700.00", "1.5", "2026-10-25", 5).valorCaucao())
				.isEqualTo(new BigDecimal("1050.00"));
	}

	// 700 × 2 ÷ 6 = 233,33; somar o valor do dia já arredondado daria 2 × 116,67 = 233,34
	@Test
	void arredondaSoNoFim() {
		assertThat(calcular("700.00", "1", "2026-10-23", 5))
				.isEqualTo(esperado("116.67", 2, "233.33", "700.00", "933.33"));
	}

	@Test
	void umDiaComDizimaArredondaParaCima() {
		assertThat(calcular("700.00", "1", "2026-10-24", 5))
				.isEqualTo(esperado("116.67", 1, "116.67", "700.00", "816.67"));
	}

	private static CalculoAssinatura calcular(String preco, String semanas, String retirada, int rodizio) {
		return Assinatura.calcular(new PedidoAssinatura(
				new BigDecimal(preco), new BigDecimal(semanas), LocalDate.parse(retirada), rodizio));
	}

	private static CalculoAssinatura esperado(String dia, int dias, String proporcional, String caucao, String total) {
		return new CalculoAssinatura(new BigDecimal(dia), dias, new BigDecimal(proporcional),
				new BigDecimal(caucao), new BigDecimal(total));
	}

}
