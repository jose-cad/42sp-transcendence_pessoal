using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class CadastroTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public CadastroTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public async Task Cadastro_cria_a_locadora_e_torna_a_pessoa_dona()
    {
        var (cliente, email, _) = await CadastrarDonoAsync(_fabrica, "Locadora Alfa");

        var eu = await EuAsync(cliente);
        Assert.True(eu.GetProperty("autenticado").GetBoolean());
        Assert.True(eu.GetProperty("ehDono").GetBoolean());
        Assert.Equal(email, eu.GetProperty("email").GetString());
        Assert.Equal("Locadora Alfa", eu.GetProperty("locadora").GetProperty("nome").GetString());

        await using var db = _fabrica.NovoContexto();
        var usuario = await db.Users.Include(u => u.Locadora).SingleAsync(u => u.Email == email);
        Assert.True(usuario.EhDono);
        Assert.Equal("Locadora Alfa", usuario.Locadora.Nome);
        Assert.Equal(eu.GetProperty("locadora").GetProperty("id").GetGuid(), usuario.LocadoraId);
    }

    [Fact]
    public async Task Cadastro_com_email_em_uso_responde_200_com_EMAIL_EM_USO()
    {
        var (_, email, senha) = await CadastrarDonoAsync(_fabrica);
        var nomeLocadora = $"Repetida {Guid.NewGuid():N}";

        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Outra Pessoa", nomeLocadora, email = email.ToUpperInvariant() + " ", senha });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await LerAsync(resposta);
        Assert.False(corpo.GetProperty("ok").GetBoolean());
        Assert.Equal("EMAIL_EM_USO", corpo.GetProperty("motivo").GetString());
        await using var db = _fabrica.NovoContexto();
        Assert.False(await db.Locadoras.AnyAsync(l => l.Nome == nomeLocadora)); // desfeita junto
    }

    [Fact]
    public async Task Cadastros_simultaneos_com_o_mesmo_email_criam_uma_conta_so()
    {
        var email = NovoEmail();
        var nomeLocadora = $"Simultanea {Guid.NewGuid():N}";

        var respostas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ =>
            NovoCliente(_fabrica, "10.0.0.2").PostAsJsonAsync("/api/conta/cadastro",
                new { nome = "Pessoa", nomeLocadora, email, senha = Senha })));

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var corpos = await Task.WhenAll(respostas.Select(LerAsync));
        Assert.Single(corpos, c => c.GetProperty("ok").GetBoolean());
        Assert.Equal(4, corpos.Count(c => c.TryGetProperty("motivo", out var m) && m.GetString() == "EMAIL_EM_USO"));
        await using var db = _fabrica.NovoContexto();
        Assert.Equal(1, await db.Locadoras.CountAsync(l => l.Nome == nomeLocadora));
    }

    [Fact]
    public async Task Cadastro_com_senha_de_9_caracteres_responde_400()
    {
        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Pessoa", nomeLocadora = "Locadora", email = NovoEmail(), senha = "123456789" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = (await LerAsync(resposta)).GetProperty("errors").GetProperty("Senha");
        Assert.Contains("A senha precisa ter de 10 a 128 caracteres.", erros.EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Cadastro_sem_nome_da_locadora_responde_400()
    {
        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Pessoa", email = NovoEmail(), senha = Senha });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = (await LerAsync(resposta)).GetProperty("errors").GetProperty("NomeLocadora");
        Assert.Contains("Informe o nome da locadora (2 a 100 caracteres).", erros.EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Nome_so_com_espacos_em_volta_de_uma_letra_responde_400()
    {
        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "  a  ", nomeLocadora = "Locadora", email = NovoEmail(), senha = Senha });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True((await LerAsync(resposta)).GetProperty("errors").TryGetProperty("Nome", out _));
    }
}
