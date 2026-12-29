using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class EntrarTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public EntrarTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static async Task<JsonElement> EntrarAsync(HttpClient cliente, string email, string senha)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerAsync(resposta);
    }

    [Fact]
    public async Task Entrar_com_email_em_outra_caixa_funciona()
    {
        var (_, email, senha) = await CadastrarDonoAsync(_fabrica);
        var cliente = NovoCliente(_fabrica);

        var corpo = await EntrarAsync(cliente, " " + email.ToUpperInvariant(), senha);

        Assert.True(corpo.GetProperty("ok").GetBoolean());
        Assert.False(corpo.GetProperty("exige2fa").GetBoolean());
        Assert.True((await EuAsync(cliente)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Senha_errada_responde_200_com_CREDENCIAIS_INVALIDAS()
    {
        var (_, email, _) = await CadastrarDonoAsync(_fabrica);
        var cliente = NovoCliente(_fabrica);

        var corpo = await EntrarAsync(cliente, email, "senha-errada-1");

        Assert.False(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal("CREDENCIAIS_INVALIDAS", corpo.GetProperty("motivo").GetString());
        Assert.False((await EuAsync(cliente)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Quinta_senha_errada_bloqueia_ate_a_senha_certa()
    {
        var (_, email, senha) = await CadastrarDonoAsync(_fabrica);
        var cliente = NovoCliente(_fabrica, "10.0.0.3");
        for (var i = 0; i < 5; i++) await EntrarAsync(cliente, email, "senha-errada-1");

        var corpo = await EntrarAsync(cliente, email, senha);

        Assert.Equal("BLOQUEADO", corpo.GetProperty("motivo").GetString());
        Assert.False((await EuAsync(cliente)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Trigesima_primeira_requisicao_no_minuto_responde_429()
    {
        var cliente = NovoCliente(_fabrica, "10.0.0.4");
        var pedido = new { email = NovoEmail(), senha = Senha };
        for (var i = 0; i < 30; i++)
            Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync("/api/conta/entrar", pedido)).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await cliente.PostAsJsonAsync("/api/conta/entrar", pedido)).StatusCode);
    }

    [Fact]
    public async Task Sair_encerra_a_sessao()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await cliente.PostAsync("/api/conta/sair", null);

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.False((await EuAsync(cliente)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Eu_sem_sessao_responde_200_com_autenticado_false()
    {
        var resposta = await NovoCliente(_fabrica).GetAsync("/api/conta/eu");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.False((await LerAsync(resposta)).GetProperty("autenticado").GetBoolean());
    }
}
