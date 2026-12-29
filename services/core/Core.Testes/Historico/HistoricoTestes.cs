using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Contas;
using Core.Dados;
using Core.Historico;
using Core.Sessao;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Historico;

public class HistoricoTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public HistoricoTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private async Task<(HttpClient cliente, Guid usuarioId, Guid locadoraId)> NovoDonoAsync(string nomeLocadora = "Alfa")
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica, nomeLocadora);
        var eu = await EuAsync(cliente);
        return (cliente, eu.GetProperty("id").GetGuid(), eu.GetProperty("locadora").GetProperty("id").GetGuid());
    }

    // executa como se fosse uma requisição da operadora Ana
    private async Task ComoAnaAsync(Guid usuarioId, Guid locadoraId, Func<IServiceProvider, CoreDbContext, Task> acao)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var sessao = escopo.ServiceProvider.GetRequiredService<SessaoAtual>();
        sessao.UsuarioId = usuarioId;
        sessao.Nome = "Ana";
        sessao.LocadoraId = locadoraId;
        await acao(escopo.ServiceProvider, escopo.ServiceProvider.GetRequiredService<CoreDbContext>());
    }

    private async Task<List<AlteracaoHistorico>> LinhasAsync(Guid locadoraId, string acao)
    {
        await using var db = _fabrica.NovoContexto();
        return await db.Historico.Where(h => h.LocadoraId == locadoraId && h.Acao == acao).OrderBy(h => h.Em).ToListAsync();
    }

    [Fact]
    public async Task Cadastro_gera_CRIADO_da_locadora_e_do_usuario()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync();

        var linhas = await LinhasAsync(locadoraId, "CRIADO");

        Assert.Equal(2, linhas.Count);
        Assert.Single(linhas, h => h.Entidade == "locadora" && h.EntidadeId == locadoraId);
        Assert.Single(linhas, h => h.Entidade == "usuario" && h.EntidadeId == usuarioId);
    }

    [Fact]
    public async Task Editar_um_campo_gera_uma_linha_com_antes_e_depois()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync("Alfa");

        await ComoAnaAsync(usuarioId, locadoraId, async (_, db) =>
        {
            (await db.Locadoras.SingleAsync(l => l.Id == locadoraId)).Nome = "Beta";
            await db.SaveChangesAsync();
        });

        var linha = Assert.Single(await LinhasAsync(locadoraId, "ALTERADO"));
        Assert.Equal("locadora", linha.Entidade);
        Assert.Equal(locadoraId, linha.EntidadeId);
        Assert.Equal("nome", linha.Campo);
        Assert.Equal("Alfa", linha.Anterior);
        Assert.Equal("Beta", linha.Novo);
        Assert.Equal(usuarioId, linha.OperadorId);
        Assert.Equal("Ana", linha.OperadorNome);
        Assert.InRange(linha.Em, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.Null(linha.Motivo);
    }

    [Fact]
    public async Task Salvar_sem_mudar_valor_nao_gera_linha()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync("Alfa");

        await ComoAnaAsync(usuarioId, locadoraId, async (_, db) =>
        {
            var locadora = await db.Locadoras.SingleAsync(l => l.Id == locadoraId);
            db.Entry(locadora).Property(l => l.Nome).IsModified = true; // marcado, mas com o mesmo valor
            await db.SaveChangesAsync();
        });

        Assert.Empty(await LinhasAsync(locadoraId, "ALTERADO"));
    }

    [Fact]
    public async Task Motivo_informado_e_gravado()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync();

        await ComoAnaAsync(usuarioId, locadoraId, async (_, db) =>
        {
            var locadora = await db.Locadoras.SingleAsync(l => l.Id == locadoraId);
            locadora.Nome = "Beta";
            db.MotivoAlteracao = "Erro de digitação";
            await db.SaveChangesAsync();
            locadora.Nome = "Gama";
            await db.SaveChangesAsync();
        });

        var linhas = await LinhasAsync(locadoraId, "ALTERADO");
        Assert.Equal(2, linhas.Count);
        Assert.Equal("Erro de digitação", linhas.Single(h => h.Novo == "Beta").Motivo);
        Assert.Null(linhas.Single(h => h.Novo == "Gama").Motivo);
    }

    [Fact]
    public async Task Excluir_gera_EXCLUIDO()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync();

        await ComoAnaAsync(usuarioId, locadoraId, async (_, db) =>
        {
            db.Users.Remove(await db.Users.SingleAsync(u => u.Id == usuarioId));
            await db.SaveChangesAsync();
        });

        var linha = Assert.Single(await LinhasAsync(locadoraId, "EXCLUIDO"));
        Assert.Equal("usuario", linha.Entidade);
        Assert.Equal("Ana", linha.OperadorNome); // continua legível depois que a pessoa some
    }

    [Fact]
    public async Task Salvamento_sincrono_tambem_gera_historico()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync();

        await ComoAnaAsync(usuarioId, locadoraId, async (_, db) =>
        {
            (await db.Locadoras.SingleAsync(l => l.Id == locadoraId)).Nome = "Beta";
            db.SaveChanges();
        });

        Assert.Single(await LinhasAsync(locadoraId, "ALTERADO"));
    }

    [Fact]
    public async Task Historico_nunca_grava_campos_do_Identity()
    {
        var (_, usuarioId, locadoraId) = await NovoDonoAsync();

        await ComoAnaAsync(usuarioId, locadoraId, async (servicos, _) =>
        {
            var usuarios = servicos.GetRequiredService<UserManager<Usuario>>();
            var usuario = (await usuarios.FindByIdAsync(usuarioId.ToString()))!;
            usuario.Nome = "Nome Novo";
            Assert.True((await usuarios.ChangePasswordAsync(usuario, Senha, "outra-senha-de-teste")).Succeeded);
        });

        // só o nome aparece: hash da senha e carimbos mudaram no mesmo salvamento e ficaram de fora
        var linha = Assert.Single(await LinhasAsync(locadoraId, "ALTERADO"));
        Assert.Equal("nome", linha.Campo);
        Assert.Equal("Nome Novo", linha.Novo);
    }

    [Fact]
    public async Task Rota_devolve_o_historico_da_propria_locadora()
    {
        var (cliente, _, locadoraId) = await NovoDonoAsync();

        var linhas = await cliente.GetFromJsonAsync<JsonElement>($"/api/historico/locadora/{locadoraId}");

        var linha = Assert.Single(linhas.EnumerateArray());
        Assert.Equal("CRIADO", linha.GetProperty("acao").GetString());
        Assert.True(linha.TryGetProperty("operadorNome", out _));
        Assert.True(linha.TryGetProperty("em", out _));
    }

    [Fact]
    public async Task Rota_nao_mostra_historico_de_outra_locadora()
    {
        var (clienteA, _, _) = await NovoDonoAsync();
        var (_, _, locadoraB) = await NovoDonoAsync();

        var resposta = await clienteA.GetAsync($"/api/historico/locadora/{locadoraB}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Empty((await LerAsync(resposta)).EnumerateArray());
    }

    [Fact]
    public async Task Rota_sem_sessao_responde_401()
    {
        var resposta = await NovoCliente(_fabrica).GetAsync($"/api/historico/locadora/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Null(resposta.Headers.Location); // sem redirecionar para página de login
    }
}
