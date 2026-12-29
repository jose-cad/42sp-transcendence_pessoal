using System.Net.Http.Json;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class CookieTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public CookieTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public async Task Cookie_da_sessao_tem_as_flags_exigidas()
    {
        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Pessoa", nomeLocadora = "Locadora", email = NovoEmail(), senha = Senha });

        var cookie = Assert.Single(resposta.Headers.GetValues("Set-Cookie"), c => c.StartsWith("__Host-sessao="));
        var flags = cookie.ToLowerInvariant();
        Assert.Contains("secure", flags);
        Assert.Contains("httponly", flags);
        Assert.Contains("samesite=strict", flags);
        Assert.Contains("path=/", flags);
        Assert.DoesNotContain("expires=", flags); // some ao fechar o navegador
    }
}
