using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Locadoras;

public class EditarLocadoraTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public EditarLocadoraTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static Task<JsonElement> LocadoraAsync(HttpClient c) => c.GetFromJsonAsync<JsonElement>("/api/locadora");

    private static async Task<object> PedidoAsync(HttpClient c, string nome = "Beta", string? cnpj = null, string? endereco = null, decimal semanasCaucao = 1) =>
        new { nome, cnpj, endereco, semanasCaucao, versao = (await LocadoraAsync(c)).GetProperty("versao").GetUInt32() };

    [Fact]
    public async Task Dono_edita_e_o_historico_registra()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var antes = await LocadoraAsync(dono);
        Assert.Equal(1m, antes.GetProperty("semanasCaucao").GetDecimal());
        Assert.Equal(JsonValueKind.Null, antes.GetProperty("cnpj").ValueKind);

        var resposta = await dono.PutAsJsonAsync("/api/locadora", await PedidoAsync(dono, "Beta", "12.ABC.345/01DE-35", "Rua A, 10", 1.5m));

        var corpo = await LerAsync(resposta);
        Assert.True(corpo.GetProperty("ok").GetBoolean());
        var depois = await LocadoraAsync(dono);
        Assert.Equal("Beta", depois.GetProperty("nome").GetString());
        Assert.Equal("12ABC34501DE35", depois.GetProperty("cnpj").GetString());
        Assert.Equal("Rua A, 10", depois.GetProperty("endereco").GetString());
        Assert.Equal(1.5m, depois.GetProperty("semanasCaucao").GetDecimal());
        Assert.Equal(corpo.GetProperty("versao").GetUInt32(), depois.GetProperty("versao").GetUInt32()); // a resposta traz a versão nova
        Assert.NotEqual(antes.GetProperty("versao").GetUInt32(), depois.GetProperty("versao").GetUInt32());

        var historico = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/locadora/{antes.GetProperty("id").GetGuid()}");
        var campos = historico.EnumerateArray().Where(h => h.GetProperty("acao").GetString() == "ALTERADO").Select(h => h.GetProperty("campo").GetString());
        Assert.Equal(["cnpj", "endereco", "nome", "semanasCaucao"], campos.Order());
    }

    [Fact]
    public async Task Salvar_sem_mudar_nada_responde_ok_e_nao_grava_historico()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var id = (await LocadoraAsync(dono)).GetProperty("id").GetGuid();

        var corpo = await LerAsync(await dono.PutAsJsonAsync("/api/locadora", await PedidoAsync(dono, "Alfa", cnpj: "", endereco: " ")));

        Assert.True(corpo.GetProperty("ok").GetBoolean());
        var historico = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/locadora/{id}");
        Assert.Single(historico.EnumerateArray()); // só o CRIADO
    }

    [Fact]
    public async Task Operador_comum_recebe_403_ao_editar()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);

        Assert.Equal(HttpStatusCode.Forbidden, (await operador.PutAsJsonAsync("/api/locadora", await PedidoAsync(operador))).StatusCode);
    }

    [Fact]
    public async Task Operador_comum_le_os_dados_da_locadora()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);

        Assert.Equal("Alfa", (await LocadoraAsync(operador)).GetProperty("nome").GetString());
    }

    [Fact]
    public async Task CNPJ_invalido_responde_400()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await dono.PutAsJsonAsync("/api/locadora", await PedidoAsync(dono, cnpj: "11.222.333/0001-82"));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("CNPJ inválido.", (await LerAsync(resposta)).GetProperty("errors").GetProperty("Cnpj")[0].GetString());
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.25)]
    [InlineData(4.5)]
    public async Task Semanas_de_caucao_fora_da_regra_respondem_400(decimal semanas)
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await dono.PutAsJsonAsync("/api/locadora", await PedidoAsync(dono, semanasCaucao: semanas));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True((await LerAsync(resposta)).GetProperty("errors").TryGetProperty("SemanasCaucao", out _));
    }

    [Fact]
    public async Task Duas_edicoes_com_a_mesma_versao_a_segunda_recebe_ALTERADO_POR_OUTRO()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var primeira = await PedidoAsync(dono, "Beta");
        var segunda = await PedidoAsync(dono, "Gama"); // mesma versão: a outra tela ainda não salvou

        var corpos = await Task.WhenAll(new[] { primeira, segunda }.Select(async p => await LerAsync(await dono.PutAsJsonAsync("/api/locadora", p))));

        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Single(corpos, c => c.TryGetProperty("motivo", out var m) && m.GetString() == "ALTERADO_POR_OUTRO");
    }
}
