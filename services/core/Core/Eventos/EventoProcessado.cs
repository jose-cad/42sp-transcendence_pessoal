namespace Core.Eventos;

// Id de evento já consumido: a restrição única (PK) impede processar o mesmo evento duas vezes.
public class EventoProcessado
{
    public Guid Id { get; set; }
    public DateTimeOffset ProcessadoEm { get; set; }
}
