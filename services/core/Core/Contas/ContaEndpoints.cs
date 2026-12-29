using Core.Dados;
using Core.Locadoras;
using Core.Sessao;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Contas;

public static class ContaEndpoints
{
    public const string LimiteEntrar = "entrar";

    public static void MapConta(this IEndpointRouteBuilder app)
    {
        var conta = app.MapGroup("/api/conta");
        conta.MapPost("/cadastro", CadastrarAsync).AllowAnonymous().RequireRateLimiting(LimiteEntrar);
        conta.MapPost("/entrar", EntrarAsync).AllowAnonymous().RequireRateLimiting(LimiteEntrar);
        conta.MapPost("/sair", SairAsync).AllowAnonymous();
        conta.MapGet("/eu", EuAsync).AllowAnonymous();
    }

    private static async Task<IResult> CadastrarAsync(PedidoCadastro pedido, CoreDbContext db,
        UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var emailEmUso = Results.Ok(Resultado.Falha("EMAIL_EM_USO", "Já existe uma conta com este e-mail."));
        var email = pedido.Email.Trim();
        var usuario = new Usuario
        {
            UserName = email,
            Email = email,
            Nome = pedido.Nome.Trim(),
            EhDono = true,
            Locadora = new Locadora { Nome = pedido.NomeLocadora.Trim(), CriadaEm = DateTimeOffset.UtcNow },
        };

        // o CreateAsync salva sozinho; a transação garante locadora e dono juntos, ou nenhum dos dois
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            db.Locadoras.Add(usuario.Locadora);
            await db.SaveChangesAsync();
            try
            {
                var criacao = await usuarios.CreateAsync(usuario, pedido.Senha);
                if (criacao.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")) return emailEmUso;
                if (!criacao.Succeeded)
                    throw new InvalidOperationException("Identity recusou o cadastro: " + string.Join(", ", criacao.Errors.Select(e => e.Code)));
            }
            // dois cadastros ao mesmo tempo passam pela checagem do Identity; o índice único do banco barra o segundo
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return emailEmUso;
            }
            await tx.CommitAsync();
        }

        await entrada.SignInAsync(usuario, isPersistent: false);
        return Results.Ok(new Resultado(true));
    }

    private static async Task<IResult> EntrarAsync(PedidoEntrar pedido, SignInManager<Usuario> entrada)
    {
        var resultado = await entrada.PasswordSignInAsync(pedido.Email.Trim(), pedido.Senha, isPersistent: false, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
            return Results.Ok(Resultado.Falha("BLOQUEADO", "Muitas tentativas erradas. Tente de novo em 15 minutos."));
        if (resultado.Succeeded || resultado.RequiresTwoFactor)
            return Results.Ok(new { ok = true, exige2fa = resultado.RequiresTwoFactor });
        return Results.Ok(Resultado.Falha("CREDENCIAIS_INVALIDAS", "E-mail ou senha incorretos."));
    }

    private static async Task<IResult> SairAsync(SignInManager<Usuario> entrada)
    {
        await entrada.SignOutAsync();
        return Results.NoContent();
    }

    // Pública de propósito: o front descobre se há sessão sem gerar um 401 no console.
    private static async Task<IResult> EuAsync(SessaoAtual sessao, CoreDbContext db)
    {
        var eu = await db.Users
            .Where(u => u.Id == sessao.UsuarioId)
            .Select(u => new
            {
                autenticado = true,
                id = u.Id,
                nome = u.Nome,
                email = u.Email,
                ehDono = u.EhDono,
                locadora = new { id = u.Locadora.Id, nome = u.Locadora.Nome },
            })
            .SingleOrDefaultAsync();
        return eu is null ? Results.Ok(new { autenticado = false }) : Results.Ok(eu);
    }
}
