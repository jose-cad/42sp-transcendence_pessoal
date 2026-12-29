using Core.Dados;
using Core.Sessao;
using Microsoft.EntityFrameworkCore;

namespace Core.Historico;

public static class HistoricoEndpoints
{
    private const int MaximoLinhas = 200; // as mais recentes

    public static void MapHistorico(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/historico/{entidade}/{id:guid}", async (string entidade, Guid id, SessaoAtual sessao, CoreDbContext db) =>
            Results.Ok(await db.Historico
                .Where(h => h.LocadoraId == sessao.LocadoraId && h.Entidade == entidade && h.EntidadeId == id)
                .OrderByDescending(h => h.Em)
                .Take(MaximoLinhas)
                .Select(h => new { h.Acao, h.Campo, h.Anterior, h.Novo, h.OperadorNome, h.Em, h.Motivo })
                .ToListAsync()));
}
