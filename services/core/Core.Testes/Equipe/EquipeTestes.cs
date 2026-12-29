using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Contas;
using Core.Dados;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Equipe;

public class EquipeTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public EquipeTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static async Task<Guid> IdAsync(HttpClient cliente) => (await EuAsync(cliente)).GetProperty("id").GetGuid();

    private static async Task<JsonElement> ConvidarAsync(HttpClient dono, string email)
    {
        var resposta = await dono.PostAsJsonAsync("/api/equipe/convites", new { email });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerAsync(resposta);
    }

    [Fact]
    public async Task Dono_ve_operadores_e_convites_da_propria_locadora()
    {
        var (dono, emailDono, _) = await CadastrarDonoAsync(_fabrica);
        var (_, emailOperador, _) = await CadastrarOperadorAsync(_fabrica, dono);
        var convidado = NovoEmail();
        var conviteId = (await ConvidarAsync(dono, convidado)).GetProperty("id").GetGuid();

        var equipe = await dono.GetFromJsonAsync<JsonElement>("/api/equipe");

        var operadores = equipe.GetProperty("operadores").EnumerateArray().ToList();
        Assert.Equal([emailDono, emailOperador], operadores.Select(o => o.GetProperty("email").GetString())); // por nome: Dona, Operadora
        Assert.Equal([true, false], operadores.Select(o => o.GetProperty("ehDono").GetBoolean()));
        var convite = Assert.Single(equipe.GetProperty("convites").EnumerateArray());
        Assert.Equal(conviteId, convite.GetProperty("id").GetGuid());
        Assert.Equal(convidado, convite.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Convidar_email_com_conta_responde_EMAIL_COM_CONTA()
    {
        var (dono, email, _) = await CadastrarDonoAsync(_fabrica);

        Assert.Equal("EMAIL_COM_CONTA", (await ConvidarAsync(dono, email.ToUpperInvariant())).GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Convidar_email_ja_convidado_por_outra_locadora_responde_EMAIL_JA_CONVIDADO()
    {
        var (donoA, _, _) = await CadastrarDonoAsync(_fabrica);
        var (donoB, _, _) = await CadastrarDonoAsync(_fabrica);
        var email = NovoEmail();
        await ConvidarAsync(donoA, email);

        Assert.Equal("EMAIL_JA_CONVIDADO", (await ConvidarAsync(donoB, email)).GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Convites_simultaneos_do_mesmo_email_criam_um_so()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var email = NovoEmail();

        var corpos = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => ConvidarAsync(dono, email)));

        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Equal(4, corpos.Count(c => c.TryGetProperty("motivo", out var m) && m.GetString() == "EMAIL_JA_CONVIDADO"));
    }

    [Fact]
    public async Task Operador_comum_recebe_403_na_equipe()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);

        Assert.Equal(HttpStatusCode.Forbidden, (await operador.GetAsync("/api/equipe")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operador.PostAsJsonAsync("/api/equipe/convites", new { email = NovoEmail() })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await operador.DeleteAsync($"/api/equipe/operadores/{await IdAsync(dono)}")).StatusCode);
    }

    [Fact]
    public async Task Operador_excluido_perde_a_sessao_na_requisicao_seguinte()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);

        var exclusao = await LerAsync(await dono.DeleteAsync($"/api/equipe/operadores/{await IdAsync(operador)}"));

        Assert.True(exclusao.GetProperty("ok").GetBoolean());
        var resposta = await operador.GetAsync($"/api/historico/locadora/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Null(resposta.Headers.Location);
        Assert.False((await EuAsync(operador)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Dono_nao_exclui_a_si_mesmo()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var resposta = await dono.DeleteAsync($"/api/equipe/operadores/{await IdAsync(dono)}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True((await EuAsync(dono)).GetProperty("autenticado").GetBoolean());
    }

    [Fact]
    public async Task Duas_exclusoes_simultaneas_do_mesmo_operador_nao_dao_500()
    {
        var (dono, email, senha) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);
        var outraAba = NovoCliente(_fabrica);
        await outraAba.PostAsJsonAsync("/api/conta/entrar", new { email, senha });
        var rota = $"/api/equipe/operadores/{await IdAsync(operador)}";

        var respostas = await Task.WhenAll(dono.DeleteAsync(rota), outraAba.DeleteAsync(rota));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var corpos = await Task.WhenAll(respostas.Select(LerAsync));
        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Single(corpos, c => c.TryGetProperty("motivo", out var m) && m.GetString() == "NAO_ENCONTRADO");
    }

    // Errar a senha muda a linha do operador. Se isso acontece entre a leitura e a exclusão, a exclusão
    // não pode desistir e dizer que ele já saiu.
    [Fact]
    public async Task Operador_alterado_durante_a_exclusao_e_excluido_mesmo_assim()
    {
        var (dono, email, senha) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);
        var id = await IdAsync(operador);
        var alteraNoMeio = new AlteraAntesDeExcluir(_fabrica);
        var cliente = _fabrica
            .WithWebHostBuilder(b => b.ConfigureServices(s => s.ConfigureDbContext<CoreDbContext>(o => o.AddInterceptors(alteraNoMeio))))
            .CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await cliente.PostAsJsonAsync("/api/conta/entrar", new { email, senha });

        var corpo = await LerAsync(await cliente.DeleteAsync($"/api/equipe/operadores/{id}"));

        Assert.True(alteraNoMeio.Alterou);
        Assert.True(corpo.GetProperty("ok").GetBoolean());
        await using var db = _fabrica.NovoContexto();
        Assert.False(await db.Users.AnyAsync(u => u.Id == id));
        Assert.Equal(1, await db.Historico.CountAsync(h => h.EntidadeId == id && h.Acao == "EXCLUIDO")); // sem linha repetida
    }

    private class AlteraAntesDeExcluir(FabricaCore fabrica) : SaveChangesInterceptor
    {
        public bool Alterou { get; private set; }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData dados, InterceptionResult<int> resultado, CancellationToken ct = default)
        {
            var excluido = dados.Context!.ChangeTracker.Entries<Usuario>().SingleOrDefault(e => e.State == EntityState.Deleted);
            if (excluido is not null && !Alterou)
            {
                Alterou = true;
                await using var db = fabrica.NovoContexto();
                await db.Users.Where(u => u.Id == excluido.Entity.Id)
                    .ExecuteUpdateAsync(u => u.SetProperty(x => x.ConcurrencyStamp, "mudou"), ct);
            }
            return resultado;
        }
    }

    [Fact]
    public async Task Exclusao_e_convite_gravam_historico()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var (operador, _, _) = await CadastrarOperadorAsync(_fabrica, dono);
        var operadorId = await IdAsync(operador);
        var conviteId = (await ConvidarAsync(dono, NovoEmail())).GetProperty("id").GetGuid();

        await dono.DeleteAsync($"/api/equipe/convites/{conviteId}");
        await dono.DeleteAsync($"/api/equipe/operadores/{operadorId}");

        var doConvite = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/convite/{conviteId}");
        Assert.Equal(["EXCLUIDO", "CRIADO"], doConvite.EnumerateArray().Select(h => h.GetProperty("acao").GetString()));
        var doOperador = await dono.GetFromJsonAsync<JsonElement>($"/api/historico/usuario/{operadorId}");
        var exclusao = Assert.Single(doOperador.EnumerateArray(), h => h.GetProperty("acao").GetString() == "EXCLUIDO");
        Assert.Equal("Pessoa Dona", exclusao.GetProperty("operadorNome").GetString());
    }
}
