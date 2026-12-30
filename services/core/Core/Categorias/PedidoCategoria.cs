using System.ComponentModel.DataAnnotations;
using Core.Contas;

namespace Core.Categorias;

// Versao só é usada na edição: é a que a tela leu.
public record PedidoCategoria(
    [TamanhoAparado(2, 60, ErrorMessage = "Informe o nome da categoria (2 a 60 caracteres).")] string Nome,
    [PrecoValido] decimal PrecoKm1250,
    [PrecoValido] decimal PrecoKm1500,
    [PrecoValido] decimal PrecoLivre,
    uint Versao) : IValidatableObject
{
    // preços iguais ou decrescentes fariam a multa de km sair zero ou negativa
    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (PrecoKm1250 >= PrecoKm1500 || PrecoKm1500 >= PrecoLivre)
            yield return new ValidationResult("Os preços precisam crescer: 1250 < 1500 < livre.", [nameof(PrecoKm1500)]);
    }
}

public class PrecoValidoAttribute() : ValidationAttribute("Informe um preço maior que zero.")
{
    public override bool IsValid(object? valor) =>
        valor is decimal preco and >= 0.01m and <= 99_999.99m && decimal.Round(preco, 2) == preco;
}
