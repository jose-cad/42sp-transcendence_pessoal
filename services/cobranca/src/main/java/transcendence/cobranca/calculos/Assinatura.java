package transcendence.cobranca.calculos;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.DayOfWeek;

/** Valor pago na assinatura da locação (spec 6.1 e 6.2). */
final class Assinatura {

	private static final BigDecimal DIAS_PAGOS_NA_SEMANA = BigDecimal.valueOf(6);

	private Assinatura() {
	}

	static CalculoAssinatura calcular(PedidoAssinatura p) {
		int dias = diasProporcionais(p.dataRetirada().getDayOfWeek(), p.diaRodizio());
		// valorDia é só para mostrar: usá-lo na conta acumularia o arredondamento
		BigDecimal valorDia = proporcional(p.precoSemanal(), 1);
		BigDecimal valorProporcional = proporcional(p.precoSemanal(), dias);
		BigDecimal valorCaucao = p.precoSemanal().multiply(p.semanasCaucao()).setScale(2, RoundingMode.HALF_UP);
		return new CalculoAssinatura(valorDia, dias, valorProporcional, valorCaucao,
				valorProporcional.add(valorCaucao));
	}

	/** Dias depois da retirada até domingo, sem o rodízio se ele ainda estiver por vir. */
	private static int diasProporcionais(DayOfWeek retirada, int diaRodizio) {
		int dias = DayOfWeek.SUNDAY.getValue() - retirada.getValue();
		return diaRodizio > retirada.getValue() ? dias - 1 : dias;
	}

	private static BigDecimal proporcional(BigDecimal precoSemanal, int dias) {
		return precoSemanal.multiply(BigDecimal.valueOf(dias))
				.divide(DIAS_PAGOS_NA_SEMANA, 2, RoundingMode.HALF_UP);
	}

}
