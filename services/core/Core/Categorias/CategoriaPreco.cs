using System.ComponentModel.DataAnnotations;
using Core.Dados;
using Core.Historico;

namespace Core.Categorias;

// Grupo de carros com três preços semanais, um para cada plano (spec 6.1).
public class CategoriaPreco : IDaLocadora, IComHistorico
{
    public Guid Id { get; set; }
    public Guid LocadoraId { get; set; }
    public string Nome { get; set; } = "";
    public decimal PrecoKm1250 { get; set; }
    public decimal PrecoKm1500 { get; set; }
    public decimal PrecoLivre { get; set; }

    [Timestamp] // coluna de sistema xmin do Postgres: muda a cada alteração da linha
    public uint Versao { get; set; }
}
