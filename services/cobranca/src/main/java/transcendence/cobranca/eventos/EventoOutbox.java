package transcendence.cobranca.eventos;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.time.Instant;
import java.util.UUID;
import org.hibernate.annotations.ColumnTransformer;

// Linha da outbox: o evento é gravado junto com a mudança do dado, na mesma transação,
// e o PublicadorOutbox o envia ao RabbitMQ depois.
@Entity
@Table(name = "outbox")
public class EventoOutbox {

	@Id
	private UUID id;

	@Column(nullable = false)
	private String evento;

	// jsonb no banco; o texto vai com cast explícito
	@Column(nullable = false, columnDefinition = "jsonb")
	@ColumnTransformer(write = "?::jsonb")
	private String envelope;

	@Column(name = "criado_em", nullable = false)
	private Instant criadoEm;

	@Column(name = "enviado_em")
	private Instant enviadoEm;

	protected EventoOutbox() {
	}

	public EventoOutbox(UUID id, String evento, String envelope, Instant criadoEm) {
		this.id = id;
		this.evento = evento;
		this.envelope = envelope;
		this.criadoEm = criadoEm;
	}

	public UUID getId() {
		return id;
	}

	public String getEvento() {
		return evento;
	}

	public String getEnvelope() {
		return envelope;
	}

	public Instant getCriadoEm() {
		return criadoEm;
	}

	public Instant getEnviadoEm() {
		return enviadoEm;
	}

	public void setEnviadoEm(Instant enviadoEm) {
		this.enviadoEm = enviadoEm;
	}

}
