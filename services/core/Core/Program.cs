using Core.Dados;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// sem EnableSensitiveDataLogging: valores de parâmetros nunca vão para o log
builder.Services.AddDbContext<CoreDbContext>((sp, o) => o
    .UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Core"))
    .UseSnakeCaseNamingConvention());

// em Production o erro não tratado vira um ProblemDetails genérico, sem detalhe interno
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<CoreDbContext>().Database.Migrate();
}

app.MapGet("/api/saude", () => Results.Ok(new { status = "ok" }));

app.Run();

public partial class Program;
