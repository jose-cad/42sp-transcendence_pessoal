using System.Threading.RateLimiting;
using Core.Carros;
using Core.Categorias;
using Core.Contas;
using Core.Dados;
using Core.Equipe;
using Core.Eventos;
using Core.Historico;
using Core.Locadoras;
using Core.Sessao;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// sem EnableSensitiveDataLogging: valores de parâmetros nunca vão para o log
builder.Services.AddDbContext<CoreDbContext>((sp, o) => o
    .UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Core"))
    .UseSnakeCaseNamingConvention()
    .AddInterceptors(sp.GetRequiredService<InterceptadorHistorico>()));

builder.Services.AddSingleton<ConexaoRabbit>();
builder.Services.AddScoped<ProcessadorEventos>();
builder.Services.AddHostedService<PublicadorOutbox>();
builder.Services.AddHostedService<ConsumidorEventos>();

// em Production o erro não tratado vira um ProblemDetails genérico, sem detalhe interno
builder.Services.AddProblemDetails();

// confere os atributos dos pedidos (Pedidos.cs) antes de chamar a rota; recusado vira 400
builder.Services.AddValidation();

builder.Services.AddIdentityCore<Usuario>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.User.AllowedUserNameCharacters = ""; // vazio = sem restrição; quem confere o e-mail é o EmailValido
        o.Password.RequiredLength = 10;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.Lockout.AllowedForNewUsers = true;
    })
    .AddSignInManager()
    .AddEntityFrameworkStores<CoreDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<FabricaClaims>();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies(b =>
{
    b.ApplicationCookie!.Configure(o =>
    {
        ConfigurarCookie(o, "__Host-sessao", TimeSpan.FromHours(12));
        o.SlidingExpiration = true;
        // API: responde o status, nunca redireciona para uma página de login
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });
    b.TwoFactorUserIdCookie!.Configure(o => ConfigurarCookie(o, "__Host-2fa", TimeSpan.FromMinutes(5)));
});

// confere o carimbo de segurança em toda requisição: operador excluído perde o acesso na hora
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

builder.Services.AddAuthorizationBuilder()
    // seguro por padrão: rota sem AllowAnonymous exige sessão (endereço que não existe segue para o 404)
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAssertion(ctx => ctx.User.Identity?.IsAuthenticated == true
            || ctx.Resource is HttpContext http && http.GetEndpoint() is null)
        .Build())
    .AddPolicy("Dono", p => p.RequireClaim("eh_dono", "true"));

builder.Services.AddScoped<SessaoAtual>();
builder.Services.AddScoped<InterceptadorHistorico>();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(ContaEndpoints.LimiteEntrar, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

// o IP de quem chamou vem do nginx; as listas ficam vazias porque só ele alcança o core
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.Use((ctx, proximo) =>
{
    ctx.RequestServices.GetRequiredService<SessaoAtual>().Preencher(ctx.User);
    return proximo(ctx);
});
app.UseRateLimiter();

using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<CoreDbContext>().Database.Migrate();
}

app.MapGet("/api/saude", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapConta();
app.MapDoisFatores();
app.MapEquipe();
app.MapLocadora();
app.MapHistorico();
app.MapCategorias();
app.MapCarros();

app.Run();

static void ConfigurarCookie(CookieAuthenticationOptions o, string nome, TimeSpan validade)
{
    o.Cookie.Name = nome;
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.Path = "/";
    o.ExpireTimeSpan = validade;
}

public partial class Program;
