package transcendence.cobranca.eventos;

import java.util.List;
import java.util.UUID;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Modifying;
import org.springframework.data.jpa.repository.Query;
import org.springframework.transaction.annotation.Transactional;

public interface OutboxRepositorio extends JpaRepository<EventoOutbox, UUID> {

	List<EventoOutbox> findTop100ByEnviadoEmIsNullOrderByCriadoEmAsc();

	// o envelope guarda dado pessoal: depois de enviado fica no máximo 1 dia (LGPD); pendente nunca é apagado
	@Modifying
	@Transactional
	@Query(value = "DELETE FROM outbox WHERE enviado_em < now() - interval '1 day'", nativeQuery = true)
	int apagarEnviadosHaMaisDeUmDia();

}
