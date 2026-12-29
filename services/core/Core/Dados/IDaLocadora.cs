namespace Core.Dados;

// Dado que pertence a uma locadora: o filtro global do CoreDbContext esconde os das outras.
public interface IDaLocadora
{
    Guid LocadoraId { get; }
}
