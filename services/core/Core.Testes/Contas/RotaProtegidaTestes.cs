using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Testes.Contas;

public class RotaProtegidaTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public RotaProtegidaTestes(FabricaCore fabrica) => _fabrica = fabrica;

    // a regra que vale para rota sem AllowAnonymous nem política própria
    private async Task<bool> PermiteAsync(ClaimsPrincipal usuario, bool rotaExiste)
    {
        using var escopo = _fabrica.Services.CreateScope();
        var regra = await escopo.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();
        var ctx = new DefaultHttpContext();
        if (rotaExiste) ctx.SetEndpoint(new Endpoint(null, EndpointMetadataCollection.Empty, "rota de teste"));
        var resultado = await escopo.ServiceProvider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(usuario, ctx, regra!);
        return resultado.Succeeded;
    }

    [Fact]
    public async Task Rota_sem_marcacao_exige_sessao()
    {
        Assert.False(await PermiteAsync(new ClaimsPrincipal(new ClaimsIdentity()), rotaExiste: true));
        Assert.True(await PermiteAsync(new ClaimsPrincipal(new ClaimsIdentity("teste")), rotaExiste: true));
    }

    [Fact]
    public async Task Endereco_inexistente_nao_exige_sessao() =>
        Assert.True(await PermiteAsync(new ClaimsPrincipal(new ClaimsIdentity()), rotaExiste: false));
}
