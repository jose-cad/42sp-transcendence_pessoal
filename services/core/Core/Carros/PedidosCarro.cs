using System.ComponentModel.DataAnnotations;
using Core.Contas;

namespace Core.Carros;

public record PedidoNovoCarro(
    [PlacaValida] string Placa,
    [TamanhoAparado(2, 60, ErrorMessage = "Informe o modelo (2 a 60 caracteres).")] string Modelo,
    [AnoValido] int Ano,
    Guid CategoriaId,
    [CategoriasUberValidas] List<string> CategoriasUber,
    [KmValido] int? KmAtual,
    [KmValido] int? KmUltimaRevisao) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (KmUltimaRevisao > KmAtual)
            yield return new ValidationResult("O km da última revisão não pode passar do km atual.", [nameof(KmUltimaRevisao)]);
    }
}

// Sem km: depois da criação, quem controla o km é a cobrança.
public record PedidoEdicaoCarro(
    [PlacaValida] string Placa,
    [TamanhoAparado(2, 60, ErrorMessage = "Informe o modelo (2 a 60 caracteres).")] string Modelo,
    [AnoValido] int Ano,
    Guid CategoriaId,
    [CategoriasUberValidas] List<string> CategoriasUber,
    uint Versao);

public class PlacaValidaAttribute() : ValidationAttribute("Placa inválida.")
{
    public override bool IsValid(object? valor) => valor is string placa && Placa.EhValida(Placa.Normalizar(placa));
}

public class AnoValidoAttribute() : ValidationAttribute("Ano inválido.")
{
    public override bool IsValid(object? valor) => valor is int ano and >= 1990 && ano <= DateTime.UtcNow.Year + 1;
}

public class KmValidoAttribute() : ValidationAttribute("Km inválido.")
{
    public override bool IsValid(object? valor) => valor is int and >= 0 and <= 2_000_000;
}

public class CategoriasUberValidasAttribute() : ValidationAttribute("Categoria da Uber inválida.")
{
    public static readonly string[] Todas = ["X", "COMFORT", "BLACK"];

    public override bool IsValid(object? valor) => valor is List<string> escolhidas && escolhidas.All(Todas.Contains);
}
