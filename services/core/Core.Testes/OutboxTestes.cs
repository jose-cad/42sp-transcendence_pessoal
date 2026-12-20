using System.Text.Json;
using Core.Dados;
using Core.Eventos;
using Microsoft.EntityFrameworkCore;

namespace Core.Testes;

public class OutboxTestes : IClassFixture<FabricaCore>
{
    private readonly FabricaCore _fabrica;

    public OutboxTestes(FabricaCore fabrica) => _fabrica = fabrica;

    [Fact]
    public async Task Rollback_nao_deixa_evento_na_outbox()
    {
        await using var db = _fabrica.NovoContexto();
        var evento = EventoOutbox.Criar("teste.rollback", Guid.NewGuid(), new { x = 1 }, Guid.NewGuid());
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            db.Outbox.Add(evento);
            await db.SaveChangesAsync();
            await tx.RollbackAsync();
        }
        Assert.False(await _fabrica.NovoContexto().Outbox.AnyAsync(e => e.Id == evento.Id));
    }

    [Fact]
    public async Task Commit_grava_o_envelope_do_contrato()
    {
        var locadoraId = Guid.NewGuid();
        var correlacao = Guid.NewGuid();
        var arquivoId = Guid.NewGuid();
        var evento = EventoOutbox.Criar("teste.evento", locadoraId, new { arquivoId }, correlacao);

        await using (var db = _fabrica.NovoContexto())
        {
            db.Outbox.Add(evento);
            await db.SaveChangesAsync();
        }

        var gravado = await _fabrica.NovoContexto().Outbox.SingleAsync(e => e.Id == evento.Id);
        Assert.Equal("teste.evento", gravado.Evento);
        Assert.Null(gravado.EnviadoEm);

        using var json = JsonDocument.Parse(gravado.Envelope);
        var raiz = json.RootElement;
        Assert.Equal(evento.Id, raiz.GetProperty("id").GetGuid());
        Assert.Equal("teste.evento", raiz.GetProperty("evento").GetString());
        Assert.Equal(correlacao, raiz.GetProperty("correlacao").GetGuid());
        Assert.Equal(locadoraId, raiz.GetProperty("locadoraId").GetGuid());
        Assert.EndsWith("Z", raiz.GetProperty("ocorridoEm").GetString());
        Assert.Equal(arquivoId, raiz.GetProperty("dados").GetProperty("arquivoId").GetGuid());
    }
}
