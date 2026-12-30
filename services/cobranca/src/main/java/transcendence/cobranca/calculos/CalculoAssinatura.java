package transcendence.cobranca.calculos;

import java.math.BigDecimal;

public record CalculoAssinatura(
		BigDecimal valorDia,
		int diasProporcionais,
		BigDecimal valorProporcional,
		BigDecimal valorCaucao,
		BigDecimal total) {
}
