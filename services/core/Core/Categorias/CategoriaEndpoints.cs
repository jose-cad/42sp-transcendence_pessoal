using Core.Contas;
using Core.Dados;
using Core.Sessao;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Categorias;

public static class CategoriaEndpoints
{
    public static void MapCategorias(this IEndpointRouteBuilder app)
    {
        var categorias = app.MapGroup("/api/categorias");
        categorias.MapGet("", ListarAsync);
        categorias.MapPost("", CriarAsync);
        categorias.MapPut("/{id:guid}", EditarAsync);
    }

    private static IResult NomeEmUso() => Results.Ok(Resultado.Falha("NOME_EM_USO", "Já existe uma categoria com este nome."));

    // O filtro global deixa visíveis só as categorias da locadora da sessão.
    private static async Task<IResult> ListarAsync(CoreDbContext db) =>
        Results.Ok(await db.CategoriasPreco.OrderBy(c => c.Nome)
            .Select(c => new { c.Id, c.Nome, c.PrecoKm1250, c.PrecoKm1500, c.PrecoLivre, c.Versao }).ToListAsync());

    private static async Task<IResult> CriarAsync(PedidoCategoria pedido, CoreDbContext db, SessaoAtual sessao)
    {
        var categoria = new CategoriaPreco { LocadoraId = sessao.LocadoraId!.Value };
        Preencher(categoria, pedido);
        if (await NomeRepetidoAsync(db, categoria)) return NomeEmUso();

        db.CategoriasPreco.Add(categoria);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (NomeBarradoPeloIndice(e))
        {
            return NomeEmUso();
        }
        return Results.Ok(new { ok = true, id = categoria.Id });
    }

    private static async Task<IResult> EditarAsync(Guid id, PedidoCategoria pedido, CoreDbContext db)
    {
        var categoria = await db.CategoriasPreco.SingleOrDefaultAsync(c => c.Id == id);
        if (categoria is null) return Results.Ok(Resultado.Falha("NAO_ENCONTRADO", "Esta categoria não existe."));

        // compara com a versão que a tela leu, não com a de agora: se mudou no meio, o banco recusa
        db.Entry(categoria).Property(c => c.Versao).OriginalValue = pedido.Versao;
        Preencher(categoria, pedido);
        if (await NomeRepetidoAsync(db, categoria)) return NomeEmUso();

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Ok(Resultado.Falha("ALTERADO_POR_OUTRO", "Este cadastro foi alterado em outra tela. Recarregue para ver a versão atual."));
        }
        catch (DbUpdateException e) when (NomeBarradoPeloIndice(e))
        {
            return NomeEmUso();
        }
        return Results.Ok(new { ok = true, versao = categoria.Versao });
    }

    private static void Preencher(CategoriaPreco categoria, PedidoCategoria pedido)
    {
        categoria.Nome = pedido.Nome.Trim();
        // + 0.00m: o preço passa a ter duas casas, e o histórico grava "650.00" em vez de "650"
        categoria.PrecoKm1250 = pedido.PrecoKm1250 + 0.00m;
        categoria.PrecoKm1500 = pedido.PrecoKm1500 + 0.00m;
        categoria.PrecoLivre = pedido.PrecoLivre + 0.00m;
    }

    private static Task<bool> NomeRepetidoAsync(CoreDbContext db, CategoriaPreco categoria) =>
        db.CategoriasPreco.AnyAsync(c => c.Id != categoria.Id && c.Nome.ToLower() == categoria.Nome.ToLower());

    // dois salvamentos ao mesmo tempo com o mesmo nome: o índice único barra o segundo
    private static bool NomeBarradoPeloIndice(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
