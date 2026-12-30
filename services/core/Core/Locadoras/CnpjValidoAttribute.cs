using System.ComponentModel.DataAnnotations;

namespace Core.Locadoras;

// Opcional: nulo ou em branco passa.
public class CnpjValidoAttribute() : ValidationAttribute("CNPJ inválido.")
{
    public override bool IsValid(object? valor) =>
        Cnpj.Normalizar(valor as string) is null || Cnpj.EhValido(valor as string);
}
