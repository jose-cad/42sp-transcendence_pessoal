using System.Text.Json;
using Core.Dados;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace Core.Eventos;

// Envia ao RabbitMQ os eventos gravados na outbox, na ordem em que foram criados.
public class PublicadorOutbox(IServiceScopeFactory escopos, ConexaoRabbit conexao, ILogger<PublicadorOutbox> log) : BackgroundService
{
    private const int LoteMaximo = 100;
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
                        // com confirmação: o BasicPublishAsync só termina quando o RabbitMQ confirma
                        canal = await (await conexao.ObterAsync(ct)).CreateChannelAsync(
                            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                            ct);
                    }

                    using var escopo = escopos.CreateScope();
                    var db = escopo.ServiceProvider.GetRequiredService<CoreDbContext>();
                    await PublicarPendentesAsync(db, canal, log, ct);
                    falhasSeguidas = 0;
                }
                catch (Exception e) when (!ct.IsCancellationRequested)
                {
                    log.LogError("Falha no ciclo do publicador da outbox: {Erro}", e.GetType().Name);
                    // a recuperação automática do cliente desistiu: derruba o processo para o Docker reiniciar o core
                    if (++falhasSeguidas >= MaximoDeFalhasSeguidas)
                    {
                        log.LogCritical("Publicador da outbox com {Falhas} falhas seguidas: encerrando", falhasSeguidas);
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

    // Publica até 100 pendentes e devolve quantos o RabbitMQ confirmou. Na primeira falha para o ciclo,
    // para manter a ordem; o evento que falhou continua pendente e é tentado de novo no ciclo seguinte.
    public static async Task<int> PublicarPendentesAsync(CoreDbContext db, IChannel canal, ILogger? log, CancellationToken ct)
    {
        var pendentes = await db.Outbox
            .Where(e => e.EnviadoEm == null)
            .OrderBy(e => e.CriadoEm)
            .Take(LoteMaximo)
            .ToListAsync(ct);

        var publicados = 0;
        foreach (var evento in pendentes)
        {
            try
            {
                using var envelope = JsonDocument.Parse(evento.Envelope);
                var propriedades = new BasicProperties
                {
                    Persistent = true,
                    MessageId = evento.Id.ToString(),
                    CorrelationId = envelope.RootElement.GetProperty("correlacao").GetString(),
                    ContentType = "application/json",
                };
                await canal.BasicPublishAsync("frota", evento.Evento, mandatory: true, propriedades,
                    System.Text.Encoding.UTF8.GetBytes(evento.Envelope), ct);

                // só depois da confirmação
                evento.EnviadoEm = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
                publicados++;
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                log?.LogError("Falha ao publicar {Evento} {Id}: {Erro}", evento.Evento, evento.Id, e.GetType().Name);
                break;
            }
        }

        // o envelope guarda dado pessoal: depois de enviado fica no máximo 1 dia (LGPD); pendente nunca é apagado
        await db.Database.ExecuteSqlAsync($"DELETE FROM outbox WHERE enviado_em < now() - interval '1 day'", ct);

        return publicados;
    }

    public static Task<int> PublicarPendentesAsync(CoreDbContext db, IChannel canal, CancellationToken ct) =>
        PublicarPendentesAsync(db, canal, null, ct);
}
