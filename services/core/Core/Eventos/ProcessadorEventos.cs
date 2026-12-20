using Core.Dados;
using Microsoft.EntityFrameworkCore;

namespace Core.Eventos;

// Trata um evento recebido do RabbitMQ no máximo uma vez: o id entra em eventos_processados
// na mesma transação do tratamento, então falha no meio desfaz tudo e a repetição reprocessa.
public class ProcessadorEventos(CoreDbContext db, ILogger<ProcessadorEventos> log)
{
    // true = processou agora; false = o id já tinha sido processado.
    public async Task<bool> ProcessarAsync(Envelope envelope, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var linhas = await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO eventos_processados (id, processado_em) VALUES ({envelope.Id}, now()) ON CONFLICT (id) DO NOTHING", ct);
        if (linhas == 0) return false;

        switch (envelope.Evento)
        {
            // as próximas tarefas acrescentam os case aqui
            default:
                log.LogInformation("Evento sem tratamento {Evento} {Id}", envelope.Evento, envelope.Id);
                break;
        }

        await tx.CommitAsync(ct);
        return true;
    }
}
