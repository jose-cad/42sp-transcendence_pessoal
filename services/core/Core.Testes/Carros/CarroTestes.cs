using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Carros;

public class CarroTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public CarroTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private async Task<(HttpClient dono, Guid categoriaId)> DonoComCategoriaAsync()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        return (dono, await CriarCategoriaAsync(dono, "Básico"));
    }

    private static async Task<Guid> CriarCategoriaAsync(HttpClient c, string nome) =>
        (await LerAsync(await c.PostAsJsonAsync("/api/categorias", new { nome, precoKm1250 = 600, precoKm1500 = 700, precoLivre = 800 }))).GetProperty("id").GetGuid();

    // novo dicionário a cada chamada: o teste troca ou tira só o campo que interessa
    private static Dictionary<string, object?> Pedido(Guid categoriaId, string placa = "ABC1D29") => new()
    {
        ["placa"] = placa,
        ["modelo"] = "Fiat Mobi",
        ["ano"] = 2024,
        ["categoriaId"] = categoriaId,
        ["categoriasUber"] = new[] { "X", "COMFORT" },
        ["kmAtual"] = 45000,
        ["kmUltimaRevisao"] = 40000,
    };

    private static Dictionary<string, object?> Edicao(Guid categoriaId, uint versao, string placa = "ABC1D29")
    {
        var pedido = Pedido(categoriaId, placa);
        pedido.Remove("kmAtual");
        pedido.Remove("kmUltimaRevisao");
        pedido["versao"] = versao;
        return pedido;
    }

    private static async Task<Guid> CriarAsync(HttpClient c, Dictionary<string, object?> pedido)
    {
        var corpo = await LerAsync(await c.PostAsJsonAsync("/api/carros", pedido));
        Assert.True(corpo.GetProperty("ok").GetBoolean());
        return corpo.GetProperty("id").GetGuid();
    }

    private static Task<JsonElement> CarroAsync(HttpClient c, Guid id) => c.GetFromJsonAsync<JsonElement>($"/api/carros/{id}");

    private static async Task<uint> VersaoAsync(HttpClient c, Guid id) => (await CarroAsync(c, id)).GetProperty("versao").GetUInt32();

    private static async Task<JsonElement> EditarAsync(HttpClient c, Guid id, object pedido)
    {
        var resposta = await c.PutAsJsonAsync($"/api/carros/{id}", pedido);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerAsync(resposta);
    }

    private static void RecusadoPor(string motivo, JsonElement corpo)
    {
        Assert.False(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal(motivo, corpo.GetProperty("motivo").GetString());
    }

    // os "dados" dos eventos carro.salvo deste carro, do mais antigo para o mais novo
    private async Task<List<JsonElement>> EventosAsync(Guid carroId)
    {
        await using var db = _fabrica.NovoContexto();
        var eventos = await db.Outbox.Where(e => e.Evento == "carro.salvo").OrderBy(e => e.CriadoEm).ToListAsync();
        return [.. eventos.Select(e => JsonDocument.Parse(e.Envelope).RootElement.GetProperty("dados")).Where(d => d.GetProperty("carroId").GetGuid() == carroId)];
    }

    [Fact]
    public async Task Cria_lista_e_le_o_carro()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        await CriarAsync(dono, Pedido(categoriaId, "XYZ1234"));
        var id = await CriarAsync(dono, Pedido(categoriaId, "abc-1d29"));

        var lista = (await dono.GetFromJsonAsync<JsonElement>("/api/carros")).EnumerateArray().ToList();

        Assert.Equal(["ABC1D29", "XYZ1234"], lista.Select(c => c.GetProperty("placa").GetString())); // por placa
        var carro = await CarroAsync(dono, id);
        Assert.Equal(lista[0].GetRawText(), carro.GetRawText());
        Assert.Equal("Fiat Mobi", carro.GetProperty("modelo").GetString());
        Assert.Equal(2024, carro.GetProperty("ano").GetInt32());
        Assert.Equal(categoriaId, carro.GetProperty("categoria").GetProperty("id").GetGuid());
        Assert.Equal("Básico", carro.GetProperty("categoria").GetProperty("nome").GetString());
        Assert.Equal(["X", "COMFORT"], carro.GetProperty("categoriasUber").EnumerateArray().Select(u => u.GetString()));
        Assert.Equal(5, carro.GetProperty("diaRodizio").GetInt32());
    }

    [Fact]
    public async Task Criar_publica_carro_salvo_com_km_e_novo_true()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();

        var id = await CriarAsync(dono, Pedido(categoriaId));

        var dados = Assert.Single(await EventosAsync(id));
        Assert.Equal("ABC1D29", dados.GetProperty("placa").GetString());
        Assert.Equal("Fiat Mobi", dados.GetProperty("modelo").GetString());
        Assert.Equal(5, dados.GetProperty("diaRodizio").GetInt32());
        Assert.True(dados.GetProperty("novo").GetBoolean());
        Assert.Equal(45000, dados.GetProperty("kmAtual").GetInt32());
        Assert.Equal(40000, dados.GetProperty("kmUltimaRevisao").GetInt32());
    }

    [Fact]
    public async Task Editar_publica_carro_salvo_sem_km()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var id = await CriarAsync(dono, Pedido(categoriaId));

        var corpo = await EditarAsync(dono, id, Edicao(categoriaId, await VersaoAsync(dono, id), "ABC1D21"));

        Assert.True(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal(await VersaoAsync(dono, id), corpo.GetProperty("versao").GetUInt32()); // a resposta traz a versão nova
        var eventos = await EventosAsync(id);
        Assert.Equal(2, eventos.Count);
        Assert.Equal("ABC1D21", eventos[1].GetProperty("placa").GetString());
        Assert.Equal(1, eventos[1].GetProperty("diaRodizio").GetInt32());
        Assert.False(eventos[1].GetProperty("novo").GetBoolean());
        Assert.Equal(JsonValueKind.Null, eventos[1].GetProperty("kmAtual").ValueKind);
        Assert.Equal(JsonValueKind.Null, eventos[1].GetProperty("kmUltimaRevisao").ValueKind);
    }

    [Fact]
    public async Task Corpo_da_edicao_com_km_nao_tem_efeito()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var id = await CriarAsync(dono, Pedido(categoriaId));
        var pedido = Edicao(categoriaId, await VersaoAsync(dono, id));
        pedido["modelo"] = "Fiat Cronos";
        pedido["kmAtual"] = 1;
        pedido["kmUltimaRevisao"] = 1;

        Assert.True((await EditarAsync(dono, id, pedido)).GetProperty("ok").GetBoolean());

        var evento = (await EventosAsync(id))[1];
        Assert.Equal(JsonValueKind.Null, evento.GetProperty("kmAtual").ValueKind);
        Assert.Equal(JsonValueKind.Null, evento.GetProperty("kmUltimaRevisao").ValueKind);
    }

    [Fact]
    public async Task Placa_repetida_com_hifen_e_minuscula_responde_PLACA_EM_USO()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        await CriarAsync(dono, Pedido(categoriaId, "ABC1D23"));
        var outro = await CriarAsync(dono, Pedido(categoriaId, "XYZ1234"));

        RecusadoPor("PLACA_EM_USO", await LerAsync(await dono.PostAsJsonAsync("/api/carros", Pedido(categoriaId, "abc-1d23"))));
        RecusadoPor("PLACA_EM_USO", await EditarAsync(dono, outro, Edicao(categoriaId, await VersaoAsync(dono, outro), "abc-1d23")));

        Assert.Single(await EventosAsync(outro)); // a edição recusada não publica
    }

    [Fact]
    public async Task Criacoes_simultaneas_com_a_mesma_placa_so_uma_passa()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();

        var respostas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => dono.PostAsJsonAsync("/api/carros", Pedido(categoriaId))));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var corpos = await Task.WhenAll(respostas.Select(LerAsync));
        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Equal(4, corpos.Count(c => c.TryGetProperty("motivo", out var m) && m.GetString() == "PLACA_EM_USO"));
    }

    public static TheoryData<string, object?> CamposInvalidos => new()
    {
        { "placa", "ABC12D3" },
        { "placa", null },
        { "modelo", "A" },
        { "ano", 1989 },
        { "ano", DateTime.UtcNow.Year + 2 },
        { "categoriaId", Guid.Empty },
        { "categoriasUber", new[] { "X", "MOTO" } },
        { "categoriasUber", null },
        { "kmAtual", -1 },
        { "kmAtual", 2_000_001 },
        { "kmAtual", null },
        { "kmUltimaRevisao", null },
        { "kmUltimaRevisao", 45001 }, // passa do km atual
    };

    [Theory]
    [MemberData(nameof(CamposInvalidos))]
    public async Task Campo_invalido_responde_400(string campo, object? valor)
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var pedido = Pedido(categoriaId);
        pedido[campo] = valor;

        var resposta = await dono.PostAsJsonAsync("/api/carros", pedido);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains((await LerAsync(resposta)).GetProperty("errors").EnumerateObject(), e => e.Name.Equals(campo, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Categoria_de_outra_locadora_responde_400_ao_criar_e_ao_editar()
    {
        var (_, categoriaDaOutra) = await DonoComCategoriaAsync();
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var id = await CriarAsync(dono, Pedido(categoriaId));

        Assert.Equal(HttpStatusCode.BadRequest, (await dono.PostAsJsonAsync("/api/carros", Pedido(categoriaDaOutra, "XYZ1234"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await dono.PutAsJsonAsync($"/api/carros/{id}", Edicao(categoriaDaOutra, await VersaoAsync(dono, id)))).StatusCode);
    }

    [Fact]
    public async Task Edicao_grava_historico_com_as_categorias_da_Uber_legiveis()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var id = await CriarAsync(dono, Pedido(categoriaId));
        var pedido = Edicao(categoriaId, await VersaoAsync(dono, id));
        pedido["categoriasUber"] = new[] { "BLACK", "X" };

        await EditarAsync(dono, id, pedido);

        var historico = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/carro/{id}");
        var linha = Assert.Single(historico.EnumerateArray(), h => h.GetProperty("acao").GetString() == "ALTERADO");
        Assert.Equal("categoriasUber", linha.GetProperty("campo").GetString());
        Assert.Equal("X, COMFORT", linha.GetProperty("anterior").GetString());
        Assert.Equal("X, BLACK", linha.GetProperty("novo").GetString());
    }

    [Fact]
    public async Task Edicao_com_versao_antiga_responde_ALTERADO_POR_OUTRO_e_nao_publica()
    {
        var (dono, categoriaId) = await DonoComCategoriaAsync();
        var id = await CriarAsync(dono, Pedido(categoriaId));
        var versao = await VersaoAsync(dono, id);
        Assert.True((await EditarAsync(dono, id, Edicao(categoriaId, versao, "ABC1D21"))).GetProperty("ok").GetBoolean());

        RecusadoPor("ALTERADO_POR_OUTRO", await EditarAsync(dono, id, Edicao(categoriaId, versao, "ABC1D22")));

        Assert.Equal(2, (await EventosAsync(id)).Count);
    }

    [Fact]
    public async Task Carro_de_outra_locadora_responde_404_e_nao_edita()
    {
        var (donoA, categoriaA) = await DonoComCategoriaAsync();
        var (donoB, categoriaB) = await DonoComCategoriaAsync();
        var id = await CriarAsync(donoA, Pedido(categoriaA));
        var versao = await VersaoAsync(donoA, id);

        Assert.Equal(HttpStatusCode.NotFound, (await donoB.GetAsync($"/api/carros/{id}")).StatusCode);
        Assert.Empty((await donoB.GetFromJsonAsync<JsonElement>("/api/carros")).EnumerateArray());
        RecusadoPor("NAO_ENCONTRADO", await EditarAsync(donoB, id, Edicao(categoriaB, versao)));
        await CriarAsync(donoB, Pedido(categoriaB)); // a mesma placa vale em outra locadora
    }

    [Fact]
    public async Task Sem_sessao_responde_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await NovoCliente(_fabrica).GetAsync("/api/carros")).StatusCode);
    }
}
