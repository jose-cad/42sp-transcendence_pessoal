using Core.Contas;
using Core.Dados;
using Core.Sessao;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Equipe;

public static class EquipeEndpoints
{
    public static void MapEquipe(this IEndpointRouteBuilder app)
    {
        var equipe = app.MapGroup("/api/equipe").RequireAuthorization("Dono");
        equipe.MapGet("", ListarAsync);
        equipe.MapPost("/convites", ConvidarAsync);
        equipe.MapDelete("/convites/{id:guid}", RemoverConviteAsync);
        equipe.MapDelete("/operadores/{id:guid}", ExcluirOperadorAsync);
    }

    // Usuario não tem filtro global (o Identity procura em todas as locadoras): aqui o filtro é à mão.
    private static IQueryable<Usuario> DaEquipe(CoreDbContext db, SessaoAtual sessao) =>
        db.Users.Where(u => u.LocadoraId == sessao.LocadoraId);

    private static async Task<IResult> ListarAsync(CoreDbContext db, SessaoAtual sessao) => Results.Ok(new
    {
        operadores = await DaEquipe(db, sessao).OrderBy(u => u.Nome)
            .Select(u => new { u.Id, u.Nome, u.Email, u.EhDono }).ToListAsync(),
        convites = await db.Convites.OrderBy(c => c.CriadoEm)
            .Select(c => new { c.Id, c.Email, c.CriadoEm }).ToListAsync(),
    });

    private static async Task<IResult> ConvidarAsync(PedidoConvite pedido, CoreDbContext db, SessaoAtual sessao, UserManager<Usuario> usuarios)
    {
        var jaConvidado = Results.Ok(Resultado.Falha("EMAIL_JA_CONVIDADO", "Este e-mail já foi convidado."));
        var email = pedido.Email.Trim();
        var normalizado = usuarios.NormalizeEmail(email);

        if (await usuarios.FindByEmailAsync(email) is not null)
            return Results.Ok(Resultado.Falha("EMAIL_COM_CONTA", "Este e-mail já tem uma conta."));
        // sem filtro: o convite pode ser de outra locadora
        if (await db.Convites.IgnoreQueryFilters().AnyAsync(c => c.EmailNormalizado == normalizado)) return jaConvidado;

        var convite = new Convite
        {
            LocadoraId = sessao.LocadoraId!.Value,
            Email = email,
            EmailNormalizado = normalizado,
            CriadoEm = DateTimeOffset.UtcNow,
        };
        db.Convites.Add(convite);
        try
        {
            await db.SaveChangesAsync();
        }
        // dois convites ao mesmo tempo: o índice único barra o segundo
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return jaConvidado;
        }
        return Results.Ok(new { ok = true, id = convite.Id });
    }

    private static async Task<IResult> RemoverConviteAsync(Guid id, CoreDbContext db)
    {
        var naoEncontrado = Results.Ok(Resultado.Falha("NAO_ENCONTRADO", "Este convite já foi removido."));
        var convite = await db.Convites.SingleOrDefaultAsync(c => c.Id == id);
        if (convite is null) return naoEncontrado;

        db.Convites.Remove(convite);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) // outra aba removeu, ou a pessoa acabou de usar o convite
        {
            return naoEncontrado;
        }
        return Results.Ok(new Resultado(true));
    }

    private static async Task<IResult> ExcluirOperadorAsync(Guid id, CoreDbContext db, SessaoAtual sessao, UserManager<Usuario> usuarios)
    {
        if (id == sessao.UsuarioId)
            return Results.Problem("O dono não pode excluir a si mesmo.", statusCode: StatusCodes.Status400BadRequest);

        // O DeleteAsync falha se a linha mudou desde a leitura. Pode ter sido excluída por outra aba, ou só
        // alterada (o operador errou a senha agora): lê de novo para saber qual dos dois.
        for (var tentativa = 0; tentativa < 10; tentativa++)
        {
            db.ChangeTracker.Clear();
            var operador = await DaEquipe(db, sessao).SingleOrDefaultAsync(u => u.Id == id);
            if (operador is null)
                return Results.Ok(Resultado.Falha("NAO_ENCONTRADO", "Este operador não faz mais parte da equipe."));
            if ((await usuarios.DeleteAsync(operador)).Succeeded) return Results.Ok(new Resultado(true));
        }
        throw new InvalidOperationException("O operador mudou em todas as tentativas de exclusão.");
    }
}
