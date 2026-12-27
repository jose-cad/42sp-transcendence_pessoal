package transcendence.cobranca;

import org.springframework.amqp.core.Binding;
import org.springframework.amqp.core.BindingBuilder;
import org.springframework.amqp.core.Queue;
import org.springframework.amqp.core.QueueBuilder;
import org.springframework.amqp.core.TopicExchange;
import org.springframework.boot.test.context.TestConfiguration;
import org.springframework.boot.testcontainers.service.connection.ServiceConnection;
import org.springframework.context.annotation.Bean;
import org.testcontainers.postgresql.PostgreSQLContainer;
import org.testcontainers.rabbitmq.RabbitMQContainer;
import org.testcontainers.utility.DockerImageName;

@TestConfiguration(proxyBeanMethods = false)
public class TestcontainersConfiguration {

	@Bean
	@ServiceConnection
	PostgreSQLContainer postgresContainer() {
		return new PostgreSQLContainer(DockerImageName.parse("postgres:18.7-trixie"));
	}

	@Bean
	@ServiceConnection
	RabbitMQContainer rabbitContainer() {
		return new RabbitMQContainer(DockerImageName.parse("rabbitmq:4.3.9"));
	}

	// Topologia de teste: no teste não existe o definicoes.json do RabbitMQ.
	@Bean
	TopicExchange frota() {
		return new TopicExchange("frota", true, false);
	}

	// o ConsumidorEventos sobe junto e precisa da fila
	@Bean
	Queue cobrancaEventos() {
		return QueueBuilder.durable("cobranca.eventos").quorum().build();
	}

	@Bean
	Queue testeSaida() {
		return QueueBuilder.durable("teste.saida").quorum().build();
	}

	@Bean
	Binding testeSaidaLigada(TopicExchange frota, Queue testeSaida) {
		return BindingBuilder.bind(testeSaida).to(frota).with("teste.evento");
	}

}
