using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class CadastroConviteTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public CadastroConviteTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private Task<HttpResponseMessage> CadastrarPorConviteAsync(string email, string ip = "10.0.0.1") =>
        NovoCliente(_fabrica, ip).PostAsJsonAsync("/api/conta/cadastro-convite", new { nome = "Pessoa", email, senha = Senha });

    private static async Task<string?> MotivoAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await LerAsync(resposta);
        return corpo.GetProperty("ok").GetBoolean() ? null : corpo.GetProperty("motivo").GetString();
    }

    [Fact]
    public async Task Convidado_se_cadastra_e_entra_na_locadora_do_dono()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);

        var (operador, email, _) = await CadastrarOperadorAsync(_fabrica, dono);

        var eu = await EuAsync(operador);
        Assert.False(eu.GetProperty("ehDono").GetBoolean());
        Assert.Equal((await EuAsync(dono)).GetProperty("locadora").GetProperty("id").GetGuid(),
            eu.GetProperty("locadora").GetProperty("id").GetGuid());
        await using var db = _fabrica.NovoContexto();
        Assert.False(await db.Convites.AnyAsync(c => c.Email == email));
    }

    [Fact]
    public async Task Convite_casa_email_com_maiuscula_e_espaco()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var email = NovoEmail();
        await dono.PostAsJsonAsync("/api/equipe/convites", new { email = " " + email.ToUpperInvariant() });

        Assert.Null(await MotivoAsync(await CadastrarPorConviteAsync(email)));
    }

    [Fact]
    public async Task Cadastro_por_convite_sem_convite_responde_SEM_CONVITE() =>
        Assert.Equal("SEM_CONVITE", await MotivoAsync(await CadastrarPorConviteAsync(NovoEmail())));

    [Fact]
    public async Task Cadastro_normal_com_email_convidado_responde_EMAIL_CONVIDADO()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var email = NovoEmail();
        await dono.PostAsJsonAsync("/api/equipe/convites", new { email });

        var resposta = await NovoCliente(_fabrica).PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Pessoa", nomeLocadora = "Outra", email = email.ToUpperInvariant(), senha = Senha });

        Assert.Equal("EMAIL_CONVIDADO", await MotivoAsync(resposta));
    }

    [Fact]
    public async Task Convite_usado_duas_vezes_ao_mesmo_tempo_cria_uma_conta_so()
    {
        var (dono, _, _) = await CadastrarDonoAsync(_fabrica);
        var email = NovoEmail();
        await dono.PostAsJsonAsync("/api/equipe/convites", new { email });

        var respostas = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => CadastrarPorConviteAsync(email, "10.0.0.2")));

        var motivos = await Task.WhenAll(respostas.Select(MotivoAsync));
        Assert.Single(motivos, m => m is null);
        Assert.Equal(4, motivos.Count(m => m == "EMAIL_EM_USO"));
        await using var db = _fabrica.NovoContexto();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == email));
    }
}
