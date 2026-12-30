using Core.Contas;
using Core.Dados;
using Core.Eventos;
using Core.Sessao;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Core.Locadoras;

public static class LocadoraEndpoints
{
    public static void MapLocadora(this IEndpointRouteBuilder app)
    {
        var locadora = app.MapGroup("/api/locadora");
        locadora.MapGet("", LerAsync);
        locadora.MapPut("", EditarAsync).RequireAuthorization("Dono");
        locadora.MapDelete("", ExcluirAsync).RequireAuthorization("Dono");
    }

    // O filtro global deixa visível só a locadora da sessão, por isso as consultas não têm Where.
    private static async Task<IResult> LerAsync(CoreDbContext db) =>
        Results.Ok(await db.Locadoras.Select(l => new { l.Id, l.Nome, l.Cnpj, l.Endereco, l.SemanasCaucao, l.Versao }).SingleAsync());

    private static async Task<IResult> EditarAsync(PedidoLocadora pedido, CoreDbContext db)
    {
        var locadora = await db.Locadoras.SingleAsync();
        // compara com a versão que a tela leu, não com a de agora: se mudou no meio, o banco recusa
        db.Entry(locadora).Property(l => l.Versao).OriginalValue = pedido.Versao;
        locadora.Nome = pedido.Nome.Trim();
        locadora.Cnpj = Cnpj.Normalizar(pedido.Cnpj);
        locadora.Endereco = string.IsNullOrWhiteSpace(pedido.Endereco) ? null : pedido.Endereco.Trim();
        locadora.SemanasCaucao = pedido.SemanasCaucao;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Ok(Resultado.Falha("ALTERADO_POR_OUTRO", "A locadora foi alterada em outra tela. Recarregue para ver a versão atual."));
        }
        return Results.Ok(new { ok = true, versao = locadora.Versao });
    }

    private static async Task<IResult> ExcluirAsync([FromBody] PedidoExcluirLocadora pedido, CoreDbContext db, SessaoAtual sessao, SignInManager<Usuario> entrada)
    {
        var id = sessao.LocadoraId!.Value;
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            // o ON DELETE CASCADE do banco apaga usuários, convites e histórico
            var apagadas = await db.Locadoras.Where(l => l.Nome == pedido.ConfirmacaoNome).ExecuteDeleteAsync();
            if (apagadas == 0)
                return Results.Problem("O nome digitado não é o da locadora.", statusCode: StatusCodes.Status400BadRequest);

            // eventos ainda guardados na outbox também levam dado pessoal
            await db.Database.ExecuteSqlAsync($"delete from outbox where envelope->>'locadoraId' = {id.ToString()}");
            db.Outbox.Add(EventoOutbox.Criar("locadora.excluida", id, new { }, Guid.NewGuid()));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        await entrada.SignOutAsync();
        return Results.Ok(new Resultado(true));
    }
}
