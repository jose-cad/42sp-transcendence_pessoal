using Core.Dados;
using Core.Historico;

namespace Core.Contas;

// E-mail liberado pelo dono: quem se cadastra com ele entra na locadora como operador.
public class Convite : IDaLocadora, IComHistorico
{
    public Guid Id { get; set; }
    public Guid LocadoraId { get; set; }
    public string Email { get; set; } = "";
    public string EmailNormalizado { get; set; } = "";
    public DateTimeOffset CriadoEm { get; set; }
}
