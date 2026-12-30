package transcendence.cobranca.calculos;

import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RestController;

@RestController
public class CalculosControlador {

	@PostMapping("/interno/calculos/assinatura")
	public CalculoAssinatura assinatura(@Valid @RequestBody PedidoAssinatura pedido) {
		return Assinatura.calcular(pedido);
	}

}
