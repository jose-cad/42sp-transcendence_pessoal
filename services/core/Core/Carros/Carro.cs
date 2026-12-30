using System.ComponentModel.DataAnnotations;
using Core.Categorias;
using Core.Dados;
using Core.Historico;

namespace Core.Carros;

// O core não guarda km: o da criação vai no evento carro.salvo e quem controla é a cobrança.
public class Carro : IDaLocadora, IComHistorico
{
    public Guid Id { get; set; }
    public Guid LocadoraId { get; set; }
    public string Placa { get; set; } = ""; // normalizada: maiúscula, sem hífen
    public string Modelo { get; set; } = "";
    public int Ano { get; set; }
    public Guid CategoriaId { get; set; }
    public CategoriaPreco Categoria { get; set; } = null!;
    public List<string> CategoriasUber { get; set; } = [];

    [Timestamp] // coluna de sistema xmin do Postgres: muda a cada alteração da linha
    public uint Versao { get; set; }
}
