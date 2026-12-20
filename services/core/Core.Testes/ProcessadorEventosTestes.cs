using System.Text.Json;
using Core.Dados;
using Core.Eventos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Core.Testes;

public class ProcessadorEventosTestes : IClassFixture<FabricaCore>, IDisposable
{
    private readonly IServiceScope _escopo;
    private readonly CoreDbContext _db;
    private readonly ProcessadorEventos _processador;

    private readonly FabricaCore _fabrica;

    public ProcessadorEventosTestes(FabricaCore fabrica)
    {
        _fabrica = fabrica;
        _escopo = fabrica.Services.CreateScope();
        _db = _escopo.ServiceProvider.GetRequiredService<CoreDbContext>();
        _processador = _escopo.ServiceProvider.GetRequiredService<ProcessadorEventos>();
    }

    public void Dispose() => _escopo.Dispose();

    [Fact]
    public async Task Evento_repetido_e_processado_uma_vez_so()
    {
        var envelope = new Envelope(Guid.NewGuid(), "teste.evento", Guid.NewGuid(), Guid.NewGuid(),
                                    DateTimeOffset.UtcNow, JsonDocument.Parse("{}").RootElement);
        Assert.True(await _processador.ProcessarAsync(envelope, CancellationToken.None));
        Assert.False(await _processador.ProcessarAsync(envelope, CancellationToken.None));
        Assert.Equal(1, await _db.EventosProcessados.CountAsync(e => e.Id == envelope.Id));
    }

    // O tratamento do evento (o `default` do switch) só escreve no log; um logger que lança
    // simula o tratamento falhando depois do insert em eventos_processados.
    [Fact]
    public async Task Falha_no_tratamento_desfaz_o_registro_do_evento()
    {
        var envelope = new Envelope(Guid.NewGuid(), "teste.evento", Guid.NewGuid(), Guid.NewGuid(),
                                    DateTimeOffset.UtcNow, JsonDocument.Parse("{}").RootElement);
        await using (var db = _fabrica.NovoContexto())
        {
            var processador = new ProcessadorEventos(db, new LoggerQueLanca());
            await Assert.ThrowsAsync<InvalidOperationException>(() => processador.ProcessarAsync(envelope, CancellationToken.None));
        }

        // o id não ficou gravado: a mensagem devolvida pelo RabbitMQ pode ser reprocessada
        Assert.False(await _fabrica.NovoContexto().EventosProcessados.AnyAsync(e => e.Id == envelope.Id));
        Assert.True(await _processador.ProcessarAsync(envelope, CancellationToken.None));
    }

    private sealed class LoggerQueLanca : ILogger<ProcessadorEventos>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel nivel) => true;
        public void Log<TState>(LogLevel nivel, EventId id, TState estado, Exception? erro, Func<TState, Exception?, string> formatador) =>
            throw new InvalidOperationException("falha simulada no tratamento");
    }
}
