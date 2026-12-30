using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Categorias;

public class CategoriaTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public CategoriaTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static object Pedido(string nome = "Básico", decimal km1250 = 600, decimal km1500 = 700, decimal livre = 800, uint versao = 0) =>
        new { nome, precoKm1250 = km1250, precoKm1500 = km1500, precoLivre = livre, versao };

    private static async Task<Guid> CriarAsync(HttpClient c, string nome = "Básico")
    {
        var corpo = await LerAsync(await c.PostAsJsonAsync("/api/categorias", Pedido(nome)));
        Assert.True(corpo.GetProperty("ok").GetBoolean());
        return corpo.GetProperty("id").GetGuid();
    }

    private static async Task<List<JsonElement>> ListarAsync(HttpClient c) =>
        [.. (await c.GetFromJsonAsync<JsonElement>("/api/categorias")).EnumerateArray()];

    private static async Task<uint> VersaoAsync(HttpClient c, Guid id) =>
        (await ListarAsync(c)).Single(x => x.GetProperty("id").GetGuid() == id).GetProperty("versao").GetUInt32();

    private static async Task<JsonElement> EditarAsync(HttpClient c, Guid id, object pedido)
    {
        var resposta = await c.PutAsJsonAsync($"/api/categorias/{id}", pedido);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerAsync(resposta);
    }

    private static void RecusadoPor(string motivo, JsonElement corpo)
    {
        Assert.False(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal(motivo, corpo.GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Cria_e_lista_a_categoria_do_exemplo_da_spec()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var id = await CriarAsync(dono, " Básico ");

        var categoria = Assert.Single(await ListarAsync(dono));
        Assert.Equal(id, categoria.GetProperty("id").GetGuid());
        Assert.Equal("Básico", categoria.GetProperty("nome").GetString());
        // o texto do JSON: o dinheiro sai com as duas casas
        Assert.Equal("600.00", categoria.GetProperty("precoKm1250").GetRawText());
        Assert.Equal("700.00", categoria.GetProperty("precoKm1500").GetRawText());
        Assert.Equal("800.00", categoria.GetProperty("precoLivre").GetRawText());
    }

    [Fact]
    public async Task Lista_por_nome()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        foreach (var nome in new[] { "Médio", "Luxo", "Básico" }) await CriarAsync(dono, nome);

        Assert.Equal(["Básico", "Luxo", "Médio"], (await ListarAsync(dono)).Select(c => c.GetProperty("nome").GetString()));
    }

    [Theory]
    [InlineData(0, 700, 800)]
    [InlineData(-1, 700, 800)]
    [InlineData(600.001, 700, 800)]
    [InlineData(600, 700, 100000)]
    public async Task Preco_fora_da_faixa_responde_400(decimal km1250, decimal km1500, decimal livre)
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await dono.PostAsJsonAsync("/api/categorias", Pedido(km1250: km1250, km1500: km1500, livre: livre));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Informe um preço maior que zero.", (await LerAsync(resposta)).GetProperty("errors").EnumerateObject().Select(e => e.Value[0].GetString()));
    }

    [Theory]
    [InlineData(700, 600, 800)]
    [InlineData(600, 800, 700)]
    [InlineData(600, 600, 800)]
    [InlineData(600, 700, 700)]
    public async Task Precos_que_nao_crescem_respondem_400(decimal km1250, decimal km1500, decimal livre)
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await dono.PostAsJsonAsync("/api/categorias", Pedido(km1250: km1250, km1500: km1500, livre: livre));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("Os preços precisam crescer: 1250 < 1500 < livre.", (await LerAsync(resposta)).GetProperty("errors").EnumerateObject().Select(e => e.Value[0].GetString()));
    }

    [Fact]
    public async Task Edicao_tambem_confere_os_precos()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var id = await CriarAsync(dono);

        var resposta = await dono.PutAsJsonAsync($"/api/categorias/{id}", Pedido(km1250: 0, versao: await VersaoAsync(dono, id)));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Nome_curto_responde_400()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        Assert.Equal(HttpStatusCode.BadRequest, (await dono.PostAsJsonAsync("/api/categorias", Pedido(" B "))).StatusCode);
    }

    [Fact]
    public async Task Nome_repetido_com_outra_caixa_responde_NOME_EM_USO()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        await CriarAsync(dono, "Básico");
        var medio = await CriarAsync(dono, "Médio");

        RecusadoPor("NOME_EM_USO", await LerAsync(await dono.PostAsJsonAsync("/api/categorias", Pedido("BÁSICO"))));
        RecusadoPor("NOME_EM_USO", await EditarAsync(dono, medio, Pedido("básico", versao: await VersaoAsync(dono, medio))));
    }

    [Fact]
    public async Task Criacoes_simultaneas_com_o_mesmo_nome_so_uma_passa()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => dono.PostAsJsonAsync("/api/categorias", Pedido())));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var corpos = await Task.WhenAll(respostas.Select(LerAsync));
        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Equal(4, corpos.Count(c => c.TryGetProperty("motivo", out var m) && m.GetString() == "NOME_EM_USO"));
        Assert.Single(await ListarAsync(dono));
    }

    [Fact]
    public async Task Edicao_grava_historico_com_antes_e_depois()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var id = await CriarAsync(dono);

        // mudar só a caixa do próprio nome não conta como nome repetido
        var corpo = await EditarAsync(dono, id, Pedido("básico", km1250: 650, versao: await VersaoAsync(dono, id)));

        Assert.True(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal(await VersaoAsync(dono, id), corpo.GetProperty("versao").GetUInt32()); // a resposta traz a versão nova
        var historico = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/categoriaPreco/{id}");
        var alterados = historico.EnumerateArray().Where(h => h.GetProperty("acao").GetString() == "ALTERADO")
            .ToDictionary(h => h.GetProperty("campo").GetString()!, h => (h.GetProperty("anterior").GetString(), h.GetProperty("novo").GetString()));
        Assert.Equal(2, alterados.Count); // os preços que não mudaram não entram
        Assert.Equal(("600.00", "650.00"), alterados["precoKm1250"]);
        Assert.Equal(("Básico", "básico"), alterados["nome"]);
    }

    [Fact]
    public async Task Edicao_com_versao_antiga_responde_ALTERADO_POR_OUTRO()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var id = await CriarAsync(dono);
        var versao = await VersaoAsync(dono, id);
        Assert.True((await EditarAsync(dono, id, Pedido(km1250: 650, versao: versao))).GetProperty("ok").GetBoolean());

        RecusadoPor("ALTERADO_POR_OUTRO", await EditarAsync(dono, id, Pedido(km1250: 620, versao: versao)));

        Assert.Equal(650m, Assert.Single(await ListarAsync(dono)).GetProperty("precoKm1250").GetDecimal());
    }

    [Fact]
    public async Task Categoria_de_outra_locadora_nao_aparece_nem_edita()
    {
        var (donoA, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var (donoB, _, _) = await CadastrarDonoAsync(_fabrica, "Beta");
        var idA = await CriarAsync(donoA);
        var versaoA = await VersaoAsync(donoA, idA);

        Assert.Empty(await ListarAsync(donoB));
        RecusadoPor("NAO_ENCONTRADO", await EditarAsync(donoB, idA, Pedido("Invadida", versao: versaoA)));

        Assert.Equal("Básico", Assert.Single(await ListarAsync(donoA)).GetProperty("nome").GetString());
        await CriarAsync(donoB); // o mesmo nome vale em outra locadora
    }

    [Fact]
    public async Task Operador_comum_tambem_cria_e_edita()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);

        var id = await CriarAsync(operador);

        Assert.True((await EditarAsync(operador, id, Pedido("Luxo", versao: await VersaoAsync(operador, id)))).GetProperty("ok").GetBoolean());
    }

    [Fact]
    public async Task Sem_sessao_responde_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await NovoCliente(_fabrica).GetAsync("/api/categorias")).StatusCode);
    }
}
