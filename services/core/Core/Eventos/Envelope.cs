using System.Text.Json;
using System.Text.Json.Serialization;

namespace Core.Eventos;

// Envelope do contrato (docs/eventos.md). Serializado em camelCase.
public record Envelope(Guid Id, string Evento, Guid Correlacao, Guid LocadoraId, DateTimeOffset OcorridoEm, JsonElement Dados)
{
    public static readonly JsonSerializerOptions Opcoes = CriarOpcoes();

    private static JsonSerializerOptions CriarOpcoes()
    {
        var opcoes = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opcoes.Converters.Add(new DataUtcConverter());
        return opcoes;
    }

    // Data e hora sempre em UTC e terminando em Z, como pede o contrato.
    private sealed class DataUtcConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type tipo, JsonSerializerOptions opcoes) =>
            reader.GetDateTimeOffset();

        public override void Write(Utf8JsonWriter writer, DateTimeOffset valor, JsonSerializerOptions opcoes) =>
            writer.WriteStringValue(valor.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFF'Z'"));
    }
}
