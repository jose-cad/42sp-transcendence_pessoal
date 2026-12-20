using Core.Eventos;
using Microsoft.EntityFrameworkCore;

namespace Core.Dados;

public class CoreDbContext(DbContextOptions<CoreDbContext> opcoes) : DbContext(opcoes)
{
    public DbSet<EventoOutbox> Outbox => Set<EventoOutbox>();
    public DbSet<EventoProcessado> EventosProcessados => Set<EventoProcessado>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<EventoOutbox>(e =>
        {
            e.ToTable("outbox");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Evento).IsRequired();
            e.Property(x => x.Envelope).HasColumnType("jsonb").IsRequired();
            e.Property(x => x.CriadoEm).IsRequired();
            // o publicador lê os pendentes por criado_em
            e.HasIndex(x => x.CriadoEm).HasFilter("enviado_em IS NULL");
        });

        modelo.Entity<EventoProcessado>(e =>
        {
            e.ToTable("eventos_processados");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.ProcessadoEm).IsRequired();
        });
    }
}
