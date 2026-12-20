using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Core.Eventos;

// Consome a fila core.eventos. Ack só depois de processar; erro devolve a mensagem com reject + requeue
// (regra de falha em docs/eventos.md). Nunca usa nack e nunca loga o conteúdo da mensagem.
public class ConsumidorEventos(IServiceScopeFactory escopos, ConexaoRabbit conexao, ILogger<ConsumidorEventos> log) : BackgroundService
{
    private const string Fila = "core.eventos";
    private const int MaximoDeFalhasSeguidas = 60; // ciclos de 1 s: cerca de 1 minuto

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        IChannel? canal = null;
        var falhasSeguidas = 0;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (canal is not { IsOpen: true })
                    {
                        if (canal is not null) await canal.DisposeAsync();
                        canal = null;
                        canal = await (await conexao.ObterAsync(ct)).CreateChannelAsync(cancellationToken: ct);
                        await canal.BasicQosAsync(0, 10, false, ct);
                        var consumidor = new AsyncEventingBasicConsumer(canal);
                        var canalAtual = canal;
                        consumidor.ReceivedAsync += (_, ea) => TratarAsync(canalAtual, ea, ct);
                        await canal.BasicConsumeAsync(Fila, autoAck: false, consumidor, ct);
                        log.LogInformation("Consumindo {Fila}", Fila);
                    }
                    falhasSeguidas = 0;
                }
                catch (Exception e) when (!ct.IsCancellationRequested)
                {
                    log.LogError("Falha ao consumir {Fila}: {Erro}", Fila, e.GetType().Name);
                    // a recuperação automática do cliente desistiu: derruba o processo para o Docker reiniciar o core
                    if (++falhasSeguidas >= MaximoDeFalhasSeguidas)
                    {
                        log.LogCritical("Consumo de {Fila} com {Falhas} falhas seguidas: encerrando", Fila, falhasSeguidas);
                        throw;
                    }
                }

                try { await Task.Delay(TimeSpan.FromSeconds(1), ct); }
                catch (OperationCanceledException) { }
            }
        }
        finally
        {
            if (canal is not null) await canal.DisposeAsync();
        }
    }

    private async Task TratarAsync(IChannel canal, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(ea.Body.Span, Envelope.Opcoes)
                ?? throw new InvalidDataException("envelope vazio");
            using var escopo = escopos.CreateScope();
            await escopo.ServiceProvider.GetRequiredService<ProcessadorEventos>().ProcessarAsync(envelope, ct);
            await canal.BasicAckAsync(ea.DeliveryTag, multiple: false, ct);
        }
        catch (Exception e)
        {
            // id e evento vêm das propriedades da mensagem, nunca do corpo
            log.LogError("Falha ao processar {Evento} {Id}: {Erro}", ea.RoutingKey, ea.BasicProperties.MessageId, e.GetType().Name);
            try
            {
                await canal.BasicRejectAsync(ea.DeliveryTag, requeue: true, CancellationToken.None);
            }
            catch (Exception r)
            {
                // sem o reject o RabbitMQ devolve a mensagem quando o canal fecha
                log.LogError("Falha ao devolver {Evento} {Id}: {Erro}", ea.RoutingKey, ea.BasicProperties.MessageId, r.GetType().Name);
            }
        }
    }
}
