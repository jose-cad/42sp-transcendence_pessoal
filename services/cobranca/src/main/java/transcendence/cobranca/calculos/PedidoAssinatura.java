package transcendence.cobranca.calculos;

import jakarta.validation.constraints.AssertTrue;
import jakarta.validation.constraints.DecimalMax;
import jakarta.validation.constraints.DecimalMin;
import jakarta.validation.constraints.Digits;
import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotNull;
import java.math.BigDecimal;
import java.time.LocalDate;

/** diaRodizio: 1 = segunda ... 5 = sexta, como em DayOfWeek. */
public record PedidoAssinatura(
		@NotNull @DecimalMin("0.01") @Digits(integer = 5, fraction = 2) BigDecimal precoSemanal,
		@NotNull @DecimalMin("1") @DecimalMax("4") @Digits(integer = 1, fraction = 1) BigDecimal semanasCaucao,
		@NotNull LocalDate dataRetirada,
		@Min(1) @Max(5) int diaRodizio) {

	private static final BigDecimal MEIA_SEMANA = new BigDecimal("0.5");

	// nulo e fora da faixa já são recusados pelas anotações do campo
	@AssertTrue(message = "as semanas de caução andam de meia em meia")
	boolean isSemanasDeMeiaEmMeia() {
		return semanasCaucao == null || semanasCaucao.compareTo(BigDecimal.TEN) > 0
				|| semanasCaucao.remainder(MEIA_SEMANA).signum() == 0;
	}

}
