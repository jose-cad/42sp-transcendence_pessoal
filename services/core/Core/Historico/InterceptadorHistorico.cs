using System.Globalization;
using System.Text.Json;
using Core.Dados;
using Core.Locadoras;
using Core.Sessao;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Core.Historico;

// O EF Core chama este código logo antes de salvar. As linhas do histórico entram no mesmo
// salvamento: ou gravam junto com a mudança, ou nenhuma das duas grava.
public class InterceptadorHistorico(SessaoAtual sessao) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData dados, InterceptionResult<int> resultado, CancellationToken ct = default)
    {
        Registrar((CoreDbContext)dados.Context!);
        return ValueTask.FromResult(resultado);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData dados, InterceptionResult<int> resultado)
    {
        Registrar((CoreDbContext)dados.Context!);
        return resultado;
    }

    private void Registrar(CoreDbContext db)
    {
        var agora = DateTimeOffset.UtcNow;
        var linhas = new List<AlteracaoHistorico>();
        foreach (var entrada in db.ChangeTracker.Entries<IComHistorico>())
        {
            AlteracaoHistorico Linha(string acao) => new()
            {
                LocadoraId = entrada.Entity.LocadoraId,
                Entidade = CamelCase(entrada.Metadata.ClrType.Name),
                EntidadeId = entrada.Entity.Id,
                Acao = acao,
                OperadorId = sessao.UsuarioId,
                OperadorNome = sessao.Nome,
                Em = agora,
                Motivo = db.MotivoAlteracao,
            };

            if (entrada.State == EntityState.Added) linhas.Add(Linha("CRIADO"));
            // o histórico some junto com a locadora, então a exclusão dela não gera linha
            if (entrada.State == EntityState.Deleted && entrada.Entity is not Locadora) linhas.Add(Linha("EXCLUIDO"));
            if (entrada.State == EntityState.Modified)
            {
                foreach (var campo in entrada.Properties.Where(p => MudouCampoNosso(entrada, p)))
                {
                    var linha = Linha("ALTERADO");
                    linha.Campo = CamelCase(campo.Metadata.Name);
                    linha.Anterior = Texto(campo.OriginalValue);
                    linha.Novo = Texto(campo.CurrentValue);
                    linhas.Add(linha);
                }
            }
        }
        db.Historico.AddRange(linhas);
        db.MotivoAlteracao = null; // vale para um salvamento só
    }

    // Só campos declarados na própria classe: os herdados do Identity (hash da senha, carimbos) nunca entram.
    // A coluna de versão (controle de concorrência) também não.
    private static bool MudouCampoNosso(EntityEntry entrada, PropertyEntry campo) =>
        campo.IsModified
        && !Equals(campo.OriginalValue, campo.CurrentValue)
        && !campo.Metadata.IsConcurrencyToken
        && campo.Metadata.PropertyInfo?.DeclaringType == entrada.Metadata.ClrType;

    private static string CamelCase(string nome) => JsonNamingPolicy.CamelCase.ConvertName(nome);

    private static string? Texto(object? valor) => valor switch
    {
        null => null,
        IEnumerable<string> lista => string.Join(", ", lista),
        DateTimeOffset or DateTime or DateOnly => ((IFormattable)valor).ToString("O", CultureInfo.InvariantCulture), // ISO 8601
        _ => Convert.ToString(valor, CultureInfo.InvariantCulture),
    };
}
