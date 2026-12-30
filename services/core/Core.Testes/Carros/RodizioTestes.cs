using Core.Carros;

namespace Core.Testes.Carros;

public class RodizioTestes
{
    [Theory]
    [InlineData("ABC1231", 1)]
    [InlineData("ABC1D21", 1)]
    [InlineData("ABC1232", 1)]
    [InlineData("ABC1D22", 1)]
    [InlineData("ABC1233", 2)]
    [InlineData("ABC1D23", 2)]
    [InlineData("ABC1234", 2)]
    [InlineData("ABC1D24", 2)]
    [InlineData("ABC1235", 3)]
    [InlineData("ABC1D25", 3)]
    [InlineData("ABC1236", 3)]
    [InlineData("ABC1D26", 3)]
    [InlineData("ABC1237", 4)]
    [InlineData("ABC1D27", 4)]
    [InlineData("ABC1238", 4)]
    [InlineData("ABC1D28", 4)]
    [InlineData("ABC1239", 5)]
    [InlineData("ABC1D29", 5)]
    [InlineData("ABC1230", 5)]
    [InlineData("ABC1D20", 5)]
    public void Dia_do_rodizio_pelo_final_da_placa(string placa, int dia) => Assert.Equal(dia, Rodizio.Dia(placa));

    [Theory]
    [InlineData("abc-1d23", "ABC1D23")]
    [InlineData(" abc 1234 ", "ABC1234")]
    public void Normalizar_tira_hifen_e_espaco_e_poe_maiusculo(string entrada, string esperado)
    {
        Assert.Equal(esperado, Placa.Normalizar(entrada));
        Assert.True(Placa.EhValida(esperado));
    }

    [Theory]
    [InlineData("AB12345")]
    [InlineData("ABCD123")]
    [InlineData("ABC12D3")]
    [InlineData("ABC12345")]
    [InlineData("")]
    public void Placa_invalida(string placa) => Assert.False(Placa.EhValida(placa));
}
