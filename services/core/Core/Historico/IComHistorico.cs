namespace Core.Historico;

// Entidade cujas mudanças ficam registradas em historico_alteracoes.
public interface IComHistorico
{
    Guid Id { get; }
    Guid LocadoraId { get; }
}
