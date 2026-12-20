package transcendence.cobranca.interno;

import java.util.Map;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

@RestController
public class SaudeControlador {

	@GetMapping("/interno/saude")
	public Map<String, String> saude() {
		return Map.of("status", "ok");
	}

}
