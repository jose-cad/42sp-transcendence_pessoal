using Core.Historico;
using Core.Locadoras;
using Microsoft.AspNetCore.Identity;

namespace Core.Contas;

// Dono ou operador. O UserName do Identity é o próprio e-mail.
public class Usuario : IdentityUser<Guid>, IComHistorico
{
    public string Nome { get; set; } = "";
    public Guid LocadoraId { get; set; }
    public Locadora Locadora { get; set; } = null!;
    public bool EhDono { get; set; }
}
