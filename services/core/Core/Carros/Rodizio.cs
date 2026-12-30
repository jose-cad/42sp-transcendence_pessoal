namespace Core.Carros;

public static class Rodizio
{
    // Dia ISO pelo final da placa: 1 e 2 = segunda (1), 3 e 4 = terça ... 9 e 0 = sexta (5).
    public static int Dia(string placaNormalizada)
    {
        var final = placaNormalizada[^1] - '0';
        return final == 0 ? 5 : (final + 1) / 2;
    }
}
