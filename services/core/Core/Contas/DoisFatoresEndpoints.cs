using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QRCoder;

namespace Core.Contas;

// 2FA por aplicativo autenticador: o celular e o core guardam a mesma chave e calculam,
// a partir dela e da hora, o mesmo código de 6 dígitos.
public static class DoisFatoresEndpoints
{
    public static void MapDoisFatores(this IEndpointRouteBuilder app)
    {
        var conta = app.MapGroup("/api/conta");
        conta.MapPost("/2fa/iniciar", IniciarAsync);
        conta.MapPost("/2fa/confirmar", ConfirmarAsync);
        conta.MapPost("/entrar/2fa", EntrarAsync).AllowAnonymous().RequireRateLimiting(ContaEndpoints.LimiteEntrar);
    }

    // Gera a chave; o 2FA só liga no confirmar, quando a pessoa prova que o celular está certo.
    private static async Task<IResult> IniciarAsync(ClaimsPrincipal sessao, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var usuario = await usuarios.GetUserAsync(sessao);
        if (usuario is null) return Results.Unauthorized();
        if (usuario.TwoFactorEnabled) return Results.Ok(Resultado.Falha("JA_ATIVO", "O 2FA já está ativo."));

        try
        {
            if (!(await usuarios.ResetAuthenticatorKeyAsync(usuario)).Succeeded) return ContaEndpoints.AlteradaEmOutraTela();
        }
        // clique repetido na primeira ativação: as duas requisições inserem a chave e o banco barra a segunda
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ContaEndpoints.AlteradaEmOutraTela();
        }
        await entrada.RefreshSignInAsync(usuario); // a chave nova troca o carimbo de segurança: sem isto a própria sessão cairia

        var chave = (await usuarios.GetAuthenticatorKeyAsync(usuario))!;
        var endereco = $"otpauth://totp/Frota:{Uri.EscapeDataString(usuario.Email!)}?secret={chave}&issuer=Frota&digits=6";
        using var qr = QRCodeGenerator.GenerateQrCode(endereco, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(qr).GetGraphic(6);
        return Results.Ok(new
        {
            ok = true,
            chave = string.Join(' ', chave.Chunk(4).Select(grupo => new string(grupo))),
            qrCode = "data:image/png;base64," + Convert.ToBase64String(png),
        });
    }

    private static async Task<IResult> ConfirmarAsync(PedidoCodigo pedido, ClaimsPrincipal sessao, UserManager<Usuario> usuarios, SignInManager<Usuario> entrada)
    {
        var usuario = await usuarios.GetUserAsync(sessao);
        if (usuario is null) return Results.Unauthorized();
        if (!await usuarios.VerifyTwoFactorTokenAsync(usuario, usuarios.Options.Tokens.AuthenticatorTokenProvider, pedido.Codigo))
            return CodigoInvalido();

        if (!(await usuarios.SetTwoFactorEnabledAsync(usuario, true)).Succeeded) return ContaEndpoints.AlteradaEmOutraTela();
        await entrada.RefreshSignInAsync(usuario);
        return Results.Ok(new Resultado(true));
    }

    // Segundo passo do login: o cookie __Host-2fa diz quem já acertou a senha.
    private static async Task<IResult> EntrarAsync(PedidoCodigo pedido, SignInManager<Usuario> entrada)
    {
        if (await entrada.GetTwoFactorAuthenticationUserAsync() is null)
            return Results.Ok(Resultado.Falha("PASSO_EXPIRADO", "O tempo para digitar o código acabou. Entre de novo."));

        var resultado = await entrada.TwoFactorAuthenticatorSignInAsync(pedido.Codigo, isPersistent: false, rememberClient: false);
        if (resultado.IsLockedOut) return ContaEndpoints.Bloqueado();
        return resultado.Succeeded ? Results.Ok(new Resultado(true)) : CodigoInvalido();
    }

    private static IResult CodigoInvalido() =>
        Results.Ok(Resultado.Falha("CODIGO_INVALIDO", "Código inválido. Confira a hora do celular e tente de novo."));
}
