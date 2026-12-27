package transcendence.cobranca;

import org.springframework.boot.autoconfigure.condition.ConditionalOnProperty;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.scheduling.annotation.EnableScheduling;
import org.springframework.scheduling.concurrent.ThreadPoolTaskScheduler;

// spring.task.scheduling.enabled é propriedade nossa (não do Spring): ligada por padrão; os testes a desligam.
@Configuration
@EnableScheduling
@ConditionalOnProperty(name = "spring.task.scheduling.enabled", havingValue = "true", matchIfMissing = true)
public class AgendamentoConfig {

	// sem o pool, todos os @Scheduled dividem uma só thread, e um envio lento travaria a outbox e os horários
	@Bean
	ThreadPoolTaskScheduler taskScheduler() {
		ThreadPoolTaskScheduler agendador = new ThreadPoolTaskScheduler();
		agendador.setPoolSize(4);
		agendador.setThreadNamePrefix("agendador-");
		return agendador;
	}

}
