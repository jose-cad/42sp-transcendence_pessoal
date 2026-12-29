namespace Core.Locadoras;

public class Locadora
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = "";
    public DateTimeOffset CriadaEm { get; set; }
}
