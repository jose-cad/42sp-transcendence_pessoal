using Core.Locadoras;

namespace Core.Testes.Locadoras;

public class CnpjTestes
{
    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000181", true)]
    [InlineData("12.ABC.345/01DE-35", true)] // alfanumérico, exemplo da Receita
    [InlineData("12abc34501de35", true)]
    [InlineData("00.000.000/E08G-12", true)] // primeiro alfanumérico emitido
    [InlineData("11.222.333/0001-82", false)]
    [InlineData("12.ABC.345/01DE-36", false)]
    [InlineData("00000000000000", false)]
    [InlineData("1122233300018", false)]
    public void EhValido_confere_os_casos_da_tabela(string entrada, bool valido) =>
        Assert.Equal(valido, Cnpj.EhValido(entrada));

    [Fact]
    public void Normalizar_tira_pontuacao_e_poe_maiusculo()
    {
        Assert.Equal("12ABC34501DE35", Cnpj.Normalizar("12abc34501de35"));
        Assert.Equal("11222333000181", Cnpj.Normalizar(" 11.222.333/0001-81 "));
        Assert.Null(Cnpj.Normalizar("  "));
    }
}
