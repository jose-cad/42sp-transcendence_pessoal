using System.ComponentModel.DataAnnotations;
using Core.Historico;

namespace Core.Locadoras;

public class Locadora : IComHistorico
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Cnpj { get; set; } // sem pontuação
    public string? Endereco { get; set; }
    public decimal SemanasCaucao { get; set; } = 1;
    public DateTimeOffset CriadaEm { get; set; }

    [Timestamp] // coluna de sistema xmin do Postgres: muda a cada alteração da linha
    public uint Versao { get; set; }

    Guid IComHistorico.LocadoraId => Id;
}
