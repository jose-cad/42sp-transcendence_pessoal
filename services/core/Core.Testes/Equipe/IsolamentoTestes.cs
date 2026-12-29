using System.Net.Http.Json;
using System.Text.Json;
using Core.Contas;
using Core.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Equipe;

public class IsolamentoTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public IsolamentoTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public void Toda_entidade_com_locadora_id_tem_filtro_global()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var entidades = escopo.ServiceProvider.GetRequiredService<CoreDbContext>().Model.GetEntityTypes()
            .Where(e => e.FindProperty("LocadoraId") is not null && e.ClrType != typeof(Usuario)) // o Identity procura o usuário em todas
            .ToList();

        Assert.Contains(entidades, e => e.ClrType == typeof(Convite));
        Assert.All(entidades, e => Assert.NotEmpty(e.GetDeclaredQueryFilters()));
    }

    [Fact]
    public async Task Dono_da_A_nao_ve_nem_exclui_nada_da_B()
    {
        var (donoA, _, _) = await CadastrarDonoAsync(_fabrica, "Alfa");
        var (donoB, emailDonoB, _) = await CadastrarDonoAsync(_fabrica, "Beta");
        var (operadorB, emailOperadorB, _) = await CadastrarOperadorAsync(_fabrica, donoB);
        var operadorId = (await EuAsync(operadorB)).GetProperty("id").GetGuid();
        var emailConviteB = NovoEmail();
        var conviteId = (await LerAsync(await donoB.PostAsJsonAsync("/api/equipe/convites", new { email = emailConviteB }))).GetProperty("id").GetGuid();

        var equipeA = await donoA.GetStringAsync("/api/equipe");
        Assert.DoesNotContain(emailDonoB, equipeA);
        Assert.DoesNotContain(emailOperadorB, equipeA);
        Assert.DoesNotContain(emailConviteB, equipeA);

        foreach (var rota in new[] { $"/api/equipe/convites/{conviteId}", $"/api/equipe/operadores/{operadorId}" })
            Assert.Equal("NAO_ENCONTRADO", (await LerAsync(await donoA.DeleteAsync(rota))).GetProperty("motivo").GetString());

        await using var db = _fabrica.NovoContexto();
        Assert.True(await db.Convites.AnyAsync(c => c.Id == conviteId));
        Assert.True(await db.Users.AnyAsync(u => u.Id == operadorId));
    }

    [Fact]
    public async Task Sem_sessao_o_filtro_nao_devolve_nada()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        await dono.PostAsJsonAsync("/api/equipe/convites", new { email = NovoEmail() });

        using var escopo = _fabrica.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<CoreDbContext>();

        Assert.Equal(0, await db.Convites.CountAsync());
        Assert.Equal(0, await db.Locadoras.CountAsync());
        Assert.Equal(0, await db.Historico.CountAsync());
    }
}
