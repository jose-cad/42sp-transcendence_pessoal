using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Carros;
using Core.Contas;
using Core.Eventos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Locadoras;

public class ExcluirLocadoraTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public ExcluirLocadoraTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static Task<HttpResponseMessage> ExcluirAsync(HttpClient cliente, string confirmacaoNome) =>
        cliente.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/locadora") { Content = JsonContent.Create(new { confirmacaoNome }) });

    // locadora com linhas em todas as tabelas: dono, operador, convite, categoria de preço, carro, histórico e token de usuário
    private async Task<(HttpClient dono, HttpClient operador, Guid locadoraId)> LocadoraCompletaAsync(string nome)
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica, nome);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);
        await dono.PostAsJsonAsync("/api/equipe/convites", new { email = NovoEmail() });
        var categoria = await LerAsync(await dono.PostAsJsonAsync("/api/categorias", new { nome = "Básico", precoKm1250 = 600, precoKm1500 = 700, precoLivre = 800 }));
        var eu = await EuAsync(dono);
        var locadoraId = eu.GetProperty("locadora").GetProperty("id").GetGuid();
        // direto no banco: pela API o carro deixaria um carro.salvo na outbox
        await using (var db = _fabrica.NovoContexto())
        {
            db.Carros.Add(new Carro { LocadoraId = locadoraId, Placa = "ABC1D23", Modelo = "Fiat Mobi", Ano = 2024, CategoriaId = categoria.GetProperty("id").GetGuid() });
            await db.SaveChangesAsync();
        }
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var usuario = (await usuarios.FindByIdAsync(eu.GetProperty("id").GetString()!))!;
        await usuarios.SetAuthenticationTokenAsync(usuario, "teste", "token", "valor");
        return (dono, operador, locadoraId);
    }

    // linhas da locadora em cada tabela com locadora_id, mais os tokens dos usuários dela
    private async Task<Dictionary<string, int>> ContarAsync(Guid locadoraId)
    {
        await using var db = _fabrica.NovoContexto();
        var tabelas = await db.Database.SqlQueryRaw<string>(
            "select table_name as \"Value\" from information_schema.columns where table_schema = 'public' and column_name = 'locadora_id'").ToListAsync();
        var contagem = new Dictionary<string, int>();
        foreach (var tabela in tabelas)
            contagem[tabela] = await db.Database.SqlQueryRaw<int>($"select count(*)::int as \"Value\" from {tabela} where locadora_id = {{0}}", locadoraId).SingleAsync();
        contagem["locadoras"] = await db.Locadoras.CountAsync(l => l.Id == locadoraId);
        contagem["usuario_tokens"] = await db.UserTokens.CountAsync(t => db.Users.Any(u => u.Id == t.UserId && u.LocadoraId == locadoraId));
        return contagem;
    }

    [Fact]
    public async Task Exclusao_apaga_todas_as_linhas_da_locadora_e_preserva_a_outra()
    {
        var (donoA, _, a) = await LocadoraCompletaAsync("Alfa");
        var (_, _, b) = await LocadoraCompletaAsync("Beta");
        Assert.All(await ContarAsync(a), t => Assert.True(t.Value > 0, $"{t.Key} sem linhas: o teste não provaria nada"));
        var antesB = await ContarAsync(b);
        await using var db = _fabrica.NovoContexto();
        var tokens = await db.UserTokens.CountAsync();

        var corpo = await LerAsync(await ExcluirAsync(donoA, "Alfa"));

        Assert.True(corpo.GetProperty("ok").GetBoolean());
        Assert.All(await ContarAsync(a), t => Assert.Equal(0, t.Value));
        Assert.Equal(antesB, await ContarAsync(b));
        Assert.Equal(tokens - 1, await db.UserTokens.CountAsync());
    }

    [Fact]
    public async Task Exclusao_apaga_os_outros_eventos_da_locadora_na_outbox_e_publica_locadora_excluida()
    {
        var (dono, _, a) = await LocadoraCompletaAsync("Alfa");
        var deA = EventoOutbox.Criar("motorista.salvo", a, new { nome = "dado pessoal" }, Guid.NewGuid());
        var deB = EventoOutbox.Criar("motorista.salvo", Guid.NewGuid(), new { }, Guid.NewGuid());
        await using var db = _fabrica.NovoContexto();
        db.Outbox.AddRange(deA, deB);
        await db.SaveChangesAsync();

        await ExcluirAsync(dono, "Alfa");

        var eventos = await _fabrica.NovoContexto().Outbox.ToListAsync();
        var doA = Assert.Single(eventos, e => JsonDocument.Parse(e.Envelope).RootElement.GetProperty("locadoraId").GetGuid() == a);
        Assert.Equal("locadora.excluida", doA.Evento);
        Assert.Contains(eventos, e => e.Id == deB.Id);
    }

    [Fact]
    public async Task Exclusao_derruba_a_sessao_dos_operadores_logados()
    {
        var (dono, operador, _) = await LocadoraCompletaAsync("Alfa");

        await ExcluirAsync(dono, "Alfa");

        Assert.False((await EuAsync(operador)).GetProperty("autenticado").GetBoolean());
        Assert.False((await EuAsync(dono)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Confirmacao_com_nome_errado_responde_400_e_nada_muda()
    {
        var (dono, _, a) = await LocadoraCompletaAsync("Alfa");
        var antes = await ContarAsync(a);

        var resposta = await ExcluirAsync(dono, "alfa");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(antes, await ContarAsync(a));
        await using var db = _fabrica.NovoContexto();
        Assert.False((await db.Outbox.ToListAsync()).Any(e => e.Envelope.Contains(a.ToString())));
    }

    [Fact]
    public async Task Exclusoes_simultaneas_nao_dao_500_e_publicam_um_evento_so()
    {
        var (dono, _, a) = await LocadoraCompletaAsync("Alfa");

        var respostas = await Task.WhenAll(ExcluirAsync(dono, "Alfa"), ExcluirAsync(dono, "Alfa"));

        Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
        Assert.All(respostas, r => Assert.True((int)r.StatusCode < 500));
        await using var db = _fabrica.NovoContexto();
        Assert.Single(await db.Outbox.Where(e => e.Evento == "locadora.excluida").ToListAsync(), e => e.Envelope.Contains(a.ToString()));
    }

    [Fact]
    public async Task Operador_comum_recebe_403_ao_excluir()
    {
        var (_, operador, _) = await LocadoraCompletaAsync("Alfa");

        Assert.Equal(HttpStatusCode.Forbidden, (await ExcluirAsync(operador, "Alfa")).StatusCode);
    }
}
