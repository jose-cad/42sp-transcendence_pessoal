namespace Core.Locadoras;

// CNPJ numérico e alfanumérico (emitido desde julho de 2026, IN RFB 2.229/2024): a conta é a mesma.
public static class Cnpj
{
    private static readonly int[] Pesos1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] Pesos2 = [6, .. Pesos1];

    // sem pontuação e em maiúsculas; em branco vira null
    public static string? Normalizar(string? entrada)
    {
        var limpo = string.Concat((entrada ?? "").Where(c => c is not ('.' or '/' or '-') && !char.IsWhiteSpace(c))).ToUpperInvariant();
        return limpo == "" ? null : limpo;
    }

    public static bool EhValido(string? entrada)
    {
        var cnpj = Normalizar(entrada);
        return cnpj is { Length: 14 }
            && cnpj[..12].All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c))
            && cnpj[12..].All(char.IsAsciiDigit)
            && cnpj.Distinct().Count() > 1 // 00000000000000 passaria na conta
            && Digito(cnpj, Pesos1) == cnpj[12] - '0'
            && Digito(cnpj, Pesos2) == cnpj[13] - '0';
    }

    // o valor de cada caractere é o código ASCII menos 48: '0' vale 0, 'A' vale 17
    private static int Digito(string cnpj, int[] pesos)
    {
        var resto = pesos.Select((peso, i) => peso * (cnpj[i] - 48)).Sum() % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
