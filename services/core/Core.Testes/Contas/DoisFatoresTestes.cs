using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Core.Testes.Apoio;
using static Core.Testes.Apoio.Contas;

namespace Core.Testes.Contas;

public class DoisFatoresTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public DoisFatoresTestes(FabricaCore fabrica) => _fabrica = fabrica;

    private static async Task<JsonElement> PostarAsync(HttpClient cliente, string rota, object? corpo = null)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/conta/" + rota, corpo ?? new { });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        return await LerAsync(resposta);
    }

    private static string? Motivo(JsonElement corpo) => corpo.GetProperty("ok").GetBoolean() ? null : corpo.GetProperty("motivo").GetString();

    private static async Task<bool> EuTemAsync(HttpClient cliente, string campo) => (await EuAsync(cliente)).GetProperty(campo).GetBoolean();

    private async Task<(HttpClient cliente, string email, string senha, string chave)> DonoCom2faAsync()
    {
        var (cliente, email, senha) = await CadastrarDonoAsync(_fabrica);
        var chave = (await PostarAsync(cliente, "2fa/iniciar")).GetProperty("chave").GetString()!;
        Assert.Null(Motivo(await PostarAsync(cliente, "2fa/confirmar", new { codigo = Totp.Codigo(chave) })));
        return (cliente, email, senha, chave);
    }

    [Fact]
    public void Totp_confere_o_vetor_da_RFC_6238() =>
        Assert.Equal("287082", Totp.Codigo("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", DateTimeOffset.FromUnixTimeSeconds(59)));

    [Fact]
    public async Task Iniciar_devolve_chave_e_QR_em_data_URL_e_a_sessao_continua()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        var corpo = await PostarAsync(cliente, "2fa/iniciar");

        Assert.Matches("^([A-Z2-7]{4} )+[A-Z2-7]{1,4}$", corpo.GetProperty("chave").GetString());
        const string prefixo = "data:image/png;base64,";
        var qr = corpo.GetProperty("qrCode").GetString()!;
        Assert.StartsWith(prefixo, qr);
        Assert.Equal("PNG"u8.ToArray(), Convert.FromBase64String(qr[prefixo.Length..])[1..4]);
        Assert.True(await EuTemAsync(cliente, "autenticado"));
    }

    [Fact]
    public async Task Dois_fatores_so_liga_depois_de_confirmado()
    {
        var (cliente, email, senha) = await CadastrarDonoAsync(_fabrica);

        await PostarAsync(cliente, "2fa/iniciar");

        Assert.False(await EuTemAsync(cliente, "doisFatores"));
        Assert.False((await PostarAsync(NovoCliente(_fabrica), "entrar", new { email, senha })).GetProperty("exige2fa").GetBoolean());
    }

    [Fact]
    public async Task Confirmar_com_codigo_errado_nao_liga()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);
        await PostarAsync(cliente, "2fa/iniciar");

        Assert.Equal("CODIGO_INVALIDO", Motivo(await PostarAsync(cliente, "2fa/confirmar", new { codigo = "000000" })));
        Assert.False(await EuTemAsync(cliente, "doisFatores"));
    }

    [Fact]
    public async Task Confirmar_sem_ter_iniciado_nao_liga()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        Assert.Equal("CODIGO_INVALIDO", Motivo(await PostarAsync(cliente, "2fa/confirmar", new { codigo = "123456" })));
    }

    [Fact]
    public async Task Confirmar_com_codigo_certo_liga_e_a_sessao_continua()
    {
        var (cliente, _, _, _) = await DonoCom2faAsync();

        Assert.True(await EuTemAsync(cliente, "autenticado"));
        Assert.True(await EuTemAsync(cliente, "doisFatores"));
    }

    [Fact]
    public async Task Entrar_com_2FA_pede_o_codigo_e_so_entra_com_o_certo()
    {
        var (_, email, senha, chave) = await DonoCom2faAsync();
        var cliente = NovoCliente(_fabrica);

        Assert.True((await PostarAsync(cliente, "entrar", new { email, senha })).GetProperty("exige2fa").GetBoolean());
        Assert.False(await EuTemAsync(cliente, "autenticado"));
        Assert.Equal("CODIGO_INVALIDO", Motivo(await PostarAsync(cliente, "entrar/2fa", new { codigo = "000000" })));
        Assert.False(await EuTemAsync(cliente, "autenticado"));

        Assert.Null(Motivo(await PostarAsync(cliente, "entrar/2fa", new { codigo = Totp.Codigo(chave) })));
        Assert.True(await EuTemAsync(cliente, "autenticado"));
    }

    [Fact]
    public async Task Quinto_codigo_errado_bloqueia_ate_o_codigo_certo()
    {
        var (_, email, senha, chave) = await DonoCom2faAsync();
        var cliente = NovoCliente(_fabrica, "10.0.0.5");
        await PostarAsync(cliente, "entrar", new { email, senha });
        for (var i = 0; i < 5; i++) await PostarAsync(cliente, "entrar/2fa", new { codigo = "000000" });

        Assert.Equal("BLOQUEADO", Motivo(await PostarAsync(cliente, "entrar/2fa", new { codigo = Totp.Codigo(chave) })));
        Assert.False(await EuTemAsync(cliente, "autenticado"));
    }

    [Fact]
    public async Task Entrar_2fa_sem_o_passo_da_senha_responde_PASSO_EXPIRADO() =>
        Assert.Equal("PASSO_EXPIRADO", Motivo(await PostarAsync(NovoCliente(_fabrica), "entrar/2fa", new { codigo = "123456" })));

    [Fact]
    public async Task Iniciar_com_2FA_ativo_responde_JA_ATIVO()
    {
        var (cliente, _, _, _) = await DonoCom2faAsync();

        Assert.Equal("JA_ATIVO", Motivo(await PostarAsync(cliente, "2fa/iniciar")));
    }

    [Fact]
    public async Task Iniciar_com_clique_repetido_nao_da_500()
    {
        var (cliente, _, _) = await CadastrarDonoAsync(_fabrica);

        var status = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => IniciarStatusAsync(cliente)));

        Assert.Contains(HttpStatusCode.OK, status);
        Assert.All(status, s => Assert.True((int)s < 500, s.ToString()));
    }

    // no clique repetido, a requisição que perde a corrida pode chegar com o carimbo antigo (401)
    private static async Task<HttpStatusCode> IniciarStatusAsync(HttpClient cliente) =>
        (await cliente.PostAsJsonAsync("/api/conta/2fa/iniciar", new { })).StatusCode;

    [Theory]
    [InlineData("12345")]
    [InlineData("12345a")]
    [InlineData("")]
    public async Task Codigo_fora_do_formato_responde_400(string codigo)
    {
        var resposta = await NovoCliente(_fabrica, "10.0.0.6").PostAsJsonAsync("/api/conta/entrar/2fa", new { codigo });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("O código tem 6 dígitos.", (await LerAsync(resposta)).GetProperty("errors").GetProperty("Codigo")[0].GetString());
    }
}
