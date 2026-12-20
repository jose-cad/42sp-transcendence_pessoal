using Core.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Testes;

public class LogTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public LogTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public void Log_de_dados_sensiveis_do_EF_desligado()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var db = escopo.ServiceProvider.GetRequiredService<CoreDbContext>();
        var opcoes = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>();
        Assert.False(opcoes!.IsSensitiveDataLoggingEnabled);
    }
}
