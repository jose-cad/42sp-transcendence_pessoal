using System.Security.Claims;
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
        conta.MapPost("/cadastro-convite", CadastrarPorConviteAsync).AllowAnonymous().RequireRateLimiting(LimiteEntrar);
        conta.MapPost("/entrar", EntrarAsync).AllowAnonymous().RequireRateLimiting(LimiteEntrar);
        conta.MapPost("/sair", SairAsync).AllowAnonymous();
        conta.MapGet("/eu", EuAsync).AllowAnonymous();
        conta.MapPut("", EditarAsync);
        // com limite: sem ele, quem pegasse uma sessão aberta poderia adivinhar a senha atual
        conta.MapPost("/senha", TrocarSenhaAsync).RequireRateLimiting(LimiteEntrar);
    }

    private static async Task<IResult> CadastrarAsync(PedidoCadastro pedido, CoreDbContext db,
        UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var email = pedido.Email.Trim();
        var normalizado = usuarios.NormalizeEmail(email);
        // sem filtro: quem se cadastra ainda não tem sessão
        if (await db.Convites.IgnoreQueryFilters().AnyAsync(c => c.EmailNormalizado == normalizado))
            return Results.Ok(Resultado.Falha("EMAIL_CONVIDADO", "Este e-mail tem um convite. Use \"Recebi um convite\"."));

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
            if (!await CriarUsuarioAsync(usuarios, usuario, pedido.Senha)) return EmailEmUso();
            await tx.CommitAsync();
        }

        await entrada.SignInAsync(usuario, isPersistent: false);
        return Results.Ok(new Resultado(true));
    }

    private static async Task<IResult> CadastrarPorConviteAsync(PedidoCadastroConvite pedido, CoreDbContext db,
        UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var email = pedido.Email.Trim();
        var normalizado = usuarios.NormalizeEmail(email);
        // o convite pode ter sumido porque a pessoa já se cadastrou com ele
        async Task<IResult> SemConviteAsync() => await usuarios.FindByEmailAsync(email) is null
            ? Results.Ok(Resultado.Falha("SEM_CONVITE", "Não há convite para este e-mail. Peça ao dono da locadora."))
            : EmailEmUso();

        var convite = await db.Convites.IgnoreQueryFilters().SingleOrDefaultAsync(c => c.EmailNormalizado == normalizado);
        if (convite is null) return await SemConviteAsync();
        var usuario = new Usuario { UserName = email, Email = email, Nome = pedido.Nome.Trim(), LocadoraId = convite.LocadoraId };

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            // apaga o convite primeiro: de dois cadastros ao mesmo tempo, só um consegue
            db.Convites.Remove(convite);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return await SemConviteAsync();
            }
            if (!await CriarUsuarioAsync(usuarios, usuario, pedido.Senha)) return EmailEmUso();
            await tx.CommitAsync();
        }

        await entrada.SignInAsync(usuario, isPersistent: false);
        return Results.Ok(new Resultado(true));
    }

    private static IResult EmailEmUso() => Results.Ok(Resultado.Falha("EMAIL_EM_USO", "Já existe uma conta com este e-mail."));

    // false = já existe conta com o e-mail
    private static async Task<bool> CriarUsuarioAsync(UserManager<Usuario> usuarios, Usuario usuario, string senha)
    {
        try
        {
            var criacao = await usuarios.CreateAsync(usuario, senha);
            if (criacao.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")) return false;
            if (!criacao.Succeeded)
                throw new InvalidOperationException("Identity recusou o cadastro: " + string.Join(", ", criacao.Errors.Select(e => e.Code)));
            return true;
        }
        // dois cadastros ao mesmo tempo passam pela checagem do Identity; o índice único do banco barra o segundo
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    private static async Task<IResult> EntrarAsync(PedidoEntrar pedido, SignInManager<Usuario> entrada)
    {
        var resultado = await entrada.PasswordSignInAsync(pedido.Email.Trim(), pedido.Senha, isPersistent: false, lockoutOnFailure: true);
        if (resultado.IsLockedOut) return Bloqueado();
        if (resultado.Succeeded || resultado.RequiresTwoFactor)
            return Results.Ok(new { ok = true, exige2fa = resultado.RequiresTwoFactor });
        return Results.Ok(Resultado.Falha("CREDENCIAIS_INVALIDAS", "E-mail ou senha incorretos."));
    }

    public static IResult Bloqueado() =>
        Results.Ok(Resultado.Falha("BLOQUEADO", "Muitas tentativas erradas. Tente de novo em 15 minutos."));

    // o Identity recusa salvar quando a conta mudou desde a leitura (clique repetido, outra aba)
    public static IResult AlteradaEmOutraTela() =>
        Results.Ok(Resultado.Falha("ALTERADO_POR_OUTRO", "Sua conta foi alterada em outra tela. Tente de novo."));

    private static async Task<IResult> EditarAsync(PedidoConta pedido, ClaimsPrincipal sessao, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var usuario = await usuarios.GetUserAsync(sessao);
        if (usuario is null) return Results.Unauthorized();
        usuario.Nome = pedido.Nome.Trim();
        if (!(await usuarios.UpdateAsync(usuario)).Succeeded) return AlteradaEmOutraTela();
        await entrada.RefreshSignInAsync(usuario); // o nome viaja no cookie
        return Results.Ok(new Resultado(true));
    }

    private static async Task<IResult> TrocarSenhaAsync(PedidoSenha pedido, ClaimsPrincipal sessao, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var usuario = await usuarios.GetUserAsync(sessao);
        if (usuario is null) return Results.Unauthorized();
        var troca = await usuarios.ChangePasswordAsync(usuario, pedido.SenhaAtual, pedido.NovaSenha);
        if (troca.Errors.Any(e => e.Code == "PasswordMismatch"))
            return Results.Ok(Resultado.Falha("SENHA_ATUAL_ERRADA", "Senha atual incorreta."));
        if (!troca.Succeeded) return AlteradaEmOutraTela();
        await entrada.RefreshSignInAsync(usuario); // esta sessão ganha o carimbo novo; as outras da mesma pessoa caem
        return Results.Ok(new Resultado(true));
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
                doisFatores = u.TwoFactorEnabled,
                locadora = new { id = u.Locadora.Id, nome = u.Locadora.Nome },
            })
            .SingleOrDefaultAsync();
        return eu is null ? Results.Ok(new { autenticado = false }) : Results.Ok(eu);
    }
}
