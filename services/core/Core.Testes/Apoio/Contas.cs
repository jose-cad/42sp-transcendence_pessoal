using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Core.Testes.Apoio;

// Atalhos de conta usados pelos testes: cliente com cookies, cadastro de dono e leitura da sessão.
public static class Contas
{
    public const string Senha = "senha-de-teste-1";

    public static string NovoEmail() => $"{Guid.NewGuid():N}@teste.com";

    // o limite de requisições é por IP: teste que entra muitas vezes usa um IP próprio
    public static HttpClient NovoCliente(FabricaCore f, string ip = "10.0.0.1")
    {
        var cliente = f.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
        });
        cliente.DefaultRequestHeaders.Add("X-Forwarded-For", ip);
        return cliente;
    }

    public static async Task<(HttpClient cliente, string email, string senha)> CadastrarDonoAsync(FabricaCore f, string? nomeLocadora = null)
    {
        var cliente = NovoCliente(f);
        var email = NovoEmail();
        var resposta = await cliente.PostAsJsonAsync("/api/conta/cadastro",
            new { nome = "Pessoa Dona", nomeLocadora = nomeLocadora ?? "Locadora Teste", email, senha = Senha });
        resposta.EnsureSuccessStatusCode();
        Assert.True((await LerAsync(resposta)).GetProperty("ok").GetBoolean());
        return (cliente, email, Senha);
    }

    // o dono convida um e-mail novo e a pessoa se cadastra por esse convite
    public static async Task<(HttpClient cliente, string email, string senha)> CadastrarOperadorAsync(FabricaCore f, HttpClient dono)
    {
        var email = NovoEmail();
        Assert.True((await LerAsync(await dono.PostAsJsonAsync("/api/equipe/convites", new { email }))).GetProperty("ok").GetBoolean());
        var cliente = NovoCliente(f);
        var resposta = await cliente.PostAsJsonAsync("/api/conta/cadastro-convite", new { nome = "Pessoa Operadora", email, senha = Senha });
        Assert.True((await LerAsync(resposta)).GetProperty("ok").GetBoolean());
        return (cliente, email, Senha);
    }

    public static Task<JsonElement> EuAsync(HttpClient c) => c.GetFromJsonAsync<JsonElement>("/api/conta/eu");

    public static Task<JsonElement> LerAsync(HttpResponseMessage resposta) => resposta.Content.ReadFromJsonAsync<JsonElement>();
}
