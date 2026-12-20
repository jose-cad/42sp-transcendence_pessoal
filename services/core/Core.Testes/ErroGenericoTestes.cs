using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace Core.Testes;

public class ErroGenericoTestes : IClassFixture<FabricaCore>
{
    private readonly HttpClient _cliente;

    public ErroGenericoTestes(FabricaCore fabrica)
    {
        // só neste teste entra um final de pipeline que lança uma exceção com detalhe interno
        _cliente = fabrica
            .WithWebHostBuilder(b => b.ConfigureServices(s => s.AddTransient<IStartupFilter, FiltroQueFalha>()))
            .CreateClient();
    }

    private class FiltroQueFalha : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Run(_ => throw new InvalidOperationException("detalhe interno secreto"));
        };
    }

    [Fact]
    public async Task Erro_nao_tratado_vira_500_sem_detalhe_interno()
    {
        var resposta = await _cliente.GetAsync("/qualquer-rota");
        Assert.Equal(HttpStatusCode.InternalServerError, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("detalhe interno secreto", corpo);
        Assert.DoesNotContain("InvalidOperationException", corpo);
    }
}
