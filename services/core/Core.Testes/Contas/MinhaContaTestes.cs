using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class MinhaContaTestes : IClassFixture<FabricaCore>
{
    private const string SenhaNova = "senha-nova-de-teste";
    private readonly FabricaCore _fabrica;

    public MinhaContaTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public async Task Trocar_nome_aparece_no_eu_e_no_historico()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await cliente.PutAsJsonAsync("/api/conta", new { nome = " Ana Nova " });

        Assert.True((await LerAsync(resposta)).GetProperty("ok").GetBoolean());
        var eu = await EuAsync(cliente);
        Assert.Equal("Ana Nova", eu.GetProperty("nome").GetString());
        var historico = await cliente.GetFromJsonAsync<JsonElement>($"/api/historico/usuario/{eu.GetProperty("id").GetGuid()}");
        var linha = Assert.Single(historico.EnumerateArray(), h => h.GetProperty("acao").GetString() == "ALTERADO");
        Assert.Equal("Pessoa Dona", linha.GetProperty("anterior").GetString());
        Assert.Equal("Ana Nova", linha.GetProperty("novo").GetString());
    }

    [Fact]
    public async Task Trocar_senha_mantem_esta_sessao_e_derruba_a_outra()
    {
        var (cliente, email, senha) = await CadastrarDonoAsync(_fabrica);
        var outro = NovoCliente(_fabrica);
        await outro.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        Assert.True((await EuAsync(outro)).GetProperty("autenticado").GetBoolean());

        var resposta = await cliente.PostAsJsonAsync("/api/conta/senha", new { senhaAtual = senha, novaSenha = SenhaNova });

        Assert.True((await LerAsync(resposta)).GetProperty("ok").GetBoolean());
        Assert.True((await EuAsync(cliente)).GetProperty("autenticado").GetBoolean());
        Assert.False((await EuAsync(outro)).GetProperty("autenticado").GetBoolean());
        var entrada = await outro.PostAsJsonAsync("/api/conta/entrar", new { email, senha = SenhaNova });
        Assert.True((await LerAsync(entrada)).GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task Senha_atual_errada_responde_SENHA_ATUAL_ERRADA()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await cliente.PostAsJsonAsync("/api/conta/senha", new { senhaAtual = "senha-errada-1", novaSenha = SenhaNova });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("SENHA_ATUAL_ERRADA", (await LerAsync(resposta)).GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Adivinhar_a_senha_atual_esbarra_no_limite_de_requisicoes()
    {
        var (_, email, senha) = await CadastrarDonoAsync(_fabrica);
        var cliente = NovoCliente(_fabrica, "10.0.0.7");
        await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha }); // conta 1 no limite

        var respostas = new List<HttpStatusCode>();
        for (var i = 0; i < 30; i++)
            respostas.Add((await cliente.PostAsJsonAsync("/api/conta/senha", new { senhaAtual = "senha-errada-1", novaSenha = SenhaNova })).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, respostas[^1]);
    }

    [Fact]
    public async Task Rotas_da_conta_exigem_sessao()
    {
        var cliente = NovoCliente(_fabrica);

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PutAsJsonAsync("/api/conta", new { nome = "Ana" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/conta/senha", new { senhaAtual = Senha, novaSenha = SenhaNova })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/conta/2fa/iniciar", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.PostAsJsonAsync("/api/conta/2fa/confirmar", new { codigo = "123456" })).StatusCode);
    }
}
