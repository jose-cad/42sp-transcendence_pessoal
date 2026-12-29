using Core.Dados;
using Core.Eventos;
using Core.Sessao;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace Core.Testes;

// Sobe um Postgres descartável e aponta o core para ele. Os testes de outras tarefas reusam.
public class FabricaCore : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.7-trixie").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Core", _postgres.GetConnectionString());
        // os testes chamam o publicador e o consumidor direto; no teste não existe rabbitmq:5671
        builder.ConfigureServices(servicos =>
        {
            var hospedados = servicos
                .Where(d => d.ServiceType == typeof(IHostedService)
                    && (d.ImplementationType == typeof(PublicadorOutbox) || d.ImplementationType == typeof(ConsumidorEventos)))
                .ToList();
            foreach (var d in hospedados) servicos.Remove(d);
        });
    }

    // Contexto novo, fora do escopo da aplicação, para reler o que outro contexto gravou.
    // Sem o filtro por locadora: os testes conferem o banco inteiro.
    public CoreDbContext NovoContexto()
    {
        _ = Services; // sobe o host, que aplica as migrations
        return new ContextoSemFiltro(new DbContextOptionsBuilder<CoreDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .UseSnakeCaseNamingConvention()
            .Options);
    }

    private class ContextoSemFiltro(DbContextOptions<CoreDbContext> opcoes) : CoreDbContext(opcoes, new SessaoAtual())
    {
        protected override void OnModelCreating(ModelBuilder modelo)
        {
            base.OnModelCreating(modelo);
            foreach (var entidade in modelo.Model.GetEntityTypes()) entidade.SetQueryFilter(null);
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
