using Core.Historico;

namespace Core.Locadoras;

public class Locadora : IComHistorico
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = "";
    public DateTimeOffset CriadaEm { get; set; }

    Guid IComHistorico.LocadoraId => Id;
}
