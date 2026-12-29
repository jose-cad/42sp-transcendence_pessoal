using System.Security.Claims;

namespace Core.Sessao;

// Quem está fazendo a requisição. Um middleware preenche a partir do cookie.
public class SessaoAtual
{
    public Guid? UsuarioId { get; set; }
    public string? Nome { get; set; }
    public Guid? LocadoraId { get; set; }
    public bool EhDono { get; set; }

    public void Preencher(ClaimsPrincipal usuario)
    {
        if (usuario.Identity?.IsAuthenticated != true) return;
        UsuarioId = Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);
        Nome = usuario.FindFirstValue("nome");
        LocadoraId = Guid.Parse(usuario.FindFirstValue("locadora_id")!);
        EhDono = usuario.HasClaim("eh_dono", "true");
    }
}
