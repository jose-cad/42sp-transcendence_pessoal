using Core.Contas;
using Core.Dados;
using Core.Eventos;
using Core.Sessao;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Carros;

public static class CarroEndpoints
{
    public static void MapCarros(this IEndpointRouteBuilder app)
    {
        var carros = app.MapGroup("/api/carros");
        carros.MapGet("", ListarAsync);
        carros.MapGet("/{id:guid}", LerAsync);
        carros.MapPost("", CriarAsync);
        carros.MapPut("/{id:guid}", EditarAsync);
    }

    private record CategoriaDoCarro(Guid Id, string Nome);

    private record CarroLido(Guid Id, string Placa, string Modelo, int Ano, CategoriaDoCarro Categoria, List<string> CategoriasUber, int DiaRodizio, uint Versao);

    private static IQueryable<CarroLido> Ler(IQueryable<Carro> carros) => carros.Select(c => new CarroLido(
        c.Id, c.Placa, c.Modelo, c.Ano, new CategoriaDoCarro(c.Categoria.Id, c.Categoria.Nome), c.CategoriasUber, Rodizio.Dia(c.Placa), c.Versao));

    private static IResult PlacaEmUso() => Results.Ok(Resultado.Falha("PLACA_EM_USO", "Já existe um carro com esta placa."));

    private static IResult CategoriaInvalida() => Results.ValidationProblem(
        new Dictionary<string, string[]> { [nameof(PedidoNovoCarro.CategoriaId)] = ["Escolha a categoria."] });

    // O filtro global deixa visíveis só os carros e as categorias da locadora da sessão.
    private static async Task<IResult> ListarAsync(CoreDbContext db) =>
        Results.Ok(await Ler(db.Carros.OrderBy(c => c.Placa)).ToListAsync());

    private static async Task<IResult> LerAsync(Guid id, CoreDbContext db) =>
        await Ler(db.Carros.Where(c => c.Id == id)).SingleOrDefaultAsync() is { } carro ? Results.Ok(carro) : Results.NotFound();

    private static async Task<IResult> CriarAsync(PedidoNovoCarro pedido, CoreDbContext db, SessaoAtual sessao)
    {
        if (!await db.CategoriasPreco.AnyAsync(c => c.Id == pedido.CategoriaId)) return CategoriaInvalida();

        var carro = new Carro { Id = Guid.NewGuid(), LocadoraId = sessao.LocadoraId!.Value };
        Preencher(carro, pedido.Placa, pedido.Modelo, pedido.Ano, pedido.CategoriaId, pedido.CategoriasUber);
        if (await PlacaRepetidaAsync(db, carro)) return PlacaEmUso();

        db.Carros.Add(carro);
        PublicarSalvo(db, carro, novo: true, pedido.KmAtual, pedido.KmUltimaRevisao);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (PlacaBarradaPeloIndice(e))
        {
            return PlacaEmUso();
        }
        return Results.Ok(new { ok = true, id = carro.Id });
    }

    private static async Task<IResult> EditarAsync(Guid id, PedidoEdicaoCarro pedido, CoreDbContext db)
    {
        var carro = await db.Carros.SingleOrDefaultAsync(c => c.Id == id);
        if (carro is null) return Results.Ok(Resultado.Falha("NAO_ENCONTRADO", "Este carro não existe."));
        if (!await db.CategoriasPreco.AnyAsync(c => c.Id == pedido.CategoriaId)) return CategoriaInvalida();

        // compara com a versão que a tela leu, não com a de agora: se mudou no meio, o banco recusa
        db.Entry(carro).Property(c => c.Versao).OriginalValue = pedido.Versao;
        Preencher(carro, pedido.Placa, pedido.Modelo, pedido.Ano, pedido.CategoriaId, pedido.CategoriasUber);
        if (await PlacaRepetidaAsync(db, carro)) return PlacaEmUso();

        PublicarSalvo(db, carro, novo: false, kmAtual: null, kmUltimaRevisao: null);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Ok(Resultado.Falha("ALTERADO_POR_OUTRO", "Este cadastro foi alterado em outra tela. Recarregue para ver a versão atual."));
        }
        catch (DbUpdateException e) when (PlacaBarradaPeloIndice(e))
        {
            return PlacaEmUso();
        }
        return Results.Ok(new { ok = true, versao = carro.Versao });
    }

    private static void Preencher(Carro carro, string placa, string modelo, int ano, Guid categoriaId, List<string> categoriasUber)
    {
        carro.Placa = Placa.Normalizar(placa);
        carro.Modelo = modelo.Trim();
        carro.Ano = ano;
        carro.CategoriaId = categoriaId;
        // sempre na mesma ordem e sem repetir: mudar só a ordem não conta como alteração no histórico
        carro.CategoriasUber = [.. CategoriasUberValidasAttribute.Todas.Where(categoriasUber.Contains)];
    }

    // entra no mesmo SaveChanges do carro; contrato em docs/eventos.md
    private static void PublicarSalvo(CoreDbContext db, Carro carro, bool novo, int? kmAtual, int? kmUltimaRevisao) =>
        db.Outbox.Add(EventoOutbox.Criar("carro.salvo", carro.LocadoraId, new
        {
            carroId = carro.Id,
            carro.Placa,
            carro.Modelo,
            diaRodizio = Rodizio.Dia(carro.Placa),
            novo,
            kmAtual,
            kmUltimaRevisao,
        }, Guid.NewGuid()));

    private static Task<bool> PlacaRepetidaAsync(CoreDbContext db, Carro carro) =>
        db.Carros.AnyAsync(c => c.Id != carro.Id && c.Placa == carro.Placa);

    // dois salvamentos ao mesmo tempo com a mesma placa: o índice único barra o segundo
    private static bool PlacaBarradaPeloIndice(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
