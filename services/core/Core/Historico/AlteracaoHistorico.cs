using Core.Dados;

namespace Core.Historico;

public class AlteracaoHistorico : IDaLocadora
{
    public Guid Id { get; set; }
    public Guid LocadoraId { get; set; }
    public string Entidade { get; set; } = "";
    public Guid EntidadeId { get; set; }
    public string Acao { get; set; } = ""; // CRIADO, ALTERADO ou EXCLUIDO
    public string? Campo { get; set; } // só em ALTERADO, com Anterior e Novo
    public string? Anterior { get; set; }
    public string? Novo { get; set; }
    public Guid? OperadorId { get; set; }
    public string? OperadorNome { get; set; } // copiado na hora: continua legível se o operador for excluído
    public DateTimeOffset Em { get; set; }
    public string? Motivo { get; set; }
}
