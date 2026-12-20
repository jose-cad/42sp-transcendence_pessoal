using System.Text.Json;

namespace Core.Eventos;

// Linha da outbox: o evento é gravado junto com a mudança do dado, na mesma transação,
// e o PublicadorOutbox o envia ao RabbitMQ depois.
public class EventoOutbox
{
    public Guid Id { get; set; }
    public string Evento { get; set; } = "";
    public string Envelope { get; set; } = ""; // jsonb
    public DateTimeOffset CriadoEm { get; set; }
    public DateTimeOffset? EnviadoEm { get; set; }

    public static EventoOutbox Criar(string evento, Guid locadoraId, object dados, Guid correlacao)
    {
        var agora = DateTimeOffset.UtcNow;
        var envelope = new Eventos.Envelope(
            Guid.NewGuid(), evento, correlacao, locadoraId, agora,
            JsonSerializer.SerializeToElement(dados, Eventos.Envelope.Opcoes));
        return new EventoOutbox
        {
            Id = envelope.Id,
            Evento = evento,
            Envelope = JsonSerializer.Serialize(envelope, Eventos.Envelope.Opcoes),
            CriadoEm = agora,
        };
    }
}
