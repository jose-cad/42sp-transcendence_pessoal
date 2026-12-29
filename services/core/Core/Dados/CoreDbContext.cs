using Core.Contas;
using Core.Eventos;
using Core.Historico;
using Core.Locadoras;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Core.Dados;

// IdentityUserContext: as tabelas de usuário do Identity, sem as de papéis
public class CoreDbContext(DbContextOptions<CoreDbContext> opcoes) : IdentityUserContext<Usuario, Guid>(opcoes)
{
    public DbSet<Locadora> Locadoras => Set<Locadora>();
    public DbSet<AlteracaoHistorico> Historico => Set<AlteracaoHistorico>();
    public DbSet<EventoOutbox> Outbox => Set<EventoOutbox>();
    public DbSet<EventoProcessado> EventosProcessados => Set<EventoProcessado>();

    // Quem corrige um dado com motivo preenche antes de salvar; vai para o histórico daquele salvamento.
    public string? MotivoAlteracao { get; set; }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        modelo.Entity<Locadora>(e =>
        {
            e.ToTable("locadoras");
            e.Property(x => x.Nome).HasMaxLength(100);
        });

        modelo.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.Property(x => x.Nome).HasMaxLength(100);
            // excluir a locadora apaga os usuários dela
            e.HasOne(x => x.Locadora).WithMany().HasForeignKey(x => x.LocadoraId).OnDelete(DeleteBehavior.Cascade);
        });
        modelo.Entity<IdentityUserClaim<Guid>>().ToTable("usuario_claims");
        modelo.Entity<IdentityUserLogin<Guid>>().ToTable("usuario_logins");
        modelo.Entity<IdentityUserToken<Guid>>().ToTable("usuario_tokens");

        modelo.Entity<AlteracaoHistorico>(e =>
        {
            e.ToTable("historico_alteracoes", t => t.HasCheckConstraint("ck_historico_alteracoes_acao", "acao IN ('CRIADO', 'ALTERADO', 'EXCLUIDO')"));
            e.HasOne<Locadora>().WithMany().HasForeignKey(x => x.LocadoraId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.LocadoraId, x.Entidade, x.EntidadeId, x.Em });
        });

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
