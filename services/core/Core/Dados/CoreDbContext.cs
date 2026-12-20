using Microsoft.EntityFrameworkCore;

namespace Core.Dados;

public class CoreDbContext(DbContextOptions<CoreDbContext> opcoes) : DbContext(opcoes)
{
}
