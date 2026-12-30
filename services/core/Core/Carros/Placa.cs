using System.Text.RegularExpressions;

namespace Core.Carros;

public static partial class Placa
{
    public static string Normalizar(string entrada) =>
        string.Concat(entrada.Where(c => c != '-' && !char.IsWhiteSpace(c))).ToUpperInvariant();

    public static bool EhValida(string normalizada) => Formato().IsMatch(normalizada);

    // antiga (ABC1234) ou Mercosul (ABC1D23): só o quinto caractere muda
    [GeneratedRegex(@"\A[A-Z]{3}[0-9][A-Z0-9][0-9]{2}\z")]
    private static partial Regex Formato();
}
