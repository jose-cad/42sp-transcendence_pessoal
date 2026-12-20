package transcendence.cobranca.interno;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;

/**
 * Nega por padrão: toda requisição exige o cabeçalho X-Interno-Token igual ao token configurado.
 * Não olha o caminho de propósito: o Spring decodifica (%69) e ignora ";x=1" ao casar a rota,
 * então um teste de prefixo no caminho bruto seria contornável.
 */
@Component
public class FiltroTokenInterno extends OncePerRequestFilter {

	private final byte[] token;

	public FiltroTokenInterno(@Value("${interno.token:}") String token) {
		this.token = token.getBytes(StandardCharsets.UTF_8);
	}

	@Override
	protected void doFilterInternal(HttpServletRequest request, HttpServletResponse response,
			FilterChain chain) throws ServletException, IOException {
		String recebido = request.getHeader("X-Interno-Token");
		// token vazio (INTERNO_TOKEN ausente) recusa tudo
		if (token.length == 0 || recebido == null
				|| !MessageDigest.isEqual(token, recebido.getBytes(StandardCharsets.UTF_8))) {
			response.setStatus(HttpServletResponse.SC_UNAUTHORIZED);
			return;
		}
		chain.doFilter(request, response);
	}

}
