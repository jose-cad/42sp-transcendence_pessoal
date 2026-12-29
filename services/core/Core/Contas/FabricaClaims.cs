using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Core.Contas;

// Claims são os dados que viajam cifrados dentro do cookie: a cada requisição já se sabe
// quem é a pessoa, de qual locadora e se é dona.
public class FabricaClaims(UserManager<Usuario> usuarios, IOptions<IdentityOptions> opcoes)
    : UserClaimsPrincipalFactory<Usuario>(usuarios, opcoes)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario usuario)
    {
        var identidade = await base.GenerateClaimsAsync(usuario);
        identidade.AddClaim(new Claim("nome", usuario.Nome));
        identidade.AddClaim(new Claim("locadora_id", usuario.LocadoraId.ToString()));
        identidade.AddClaim(new Claim("eh_dono", usuario.EhDono ? "true" : "false"));
        return identidade;
    }
}
