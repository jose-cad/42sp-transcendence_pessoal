using Core.Carros;
using Core.Categorias;
using Core.Contas;
using Core.Eventos;
using Core.Historico;
using Core.Locadoras;
using Core.Sessao;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Core.Dados;

// IdentityUserContext: as tabelas de usuário do Identity, sem as de papéis
public class CoreDbContext(DbContextOptions<CoreDbContext> opcoes, SessaoAtual sessao) : IdentityUserContext<Usuario, Guid>(opcoes)
{
    public DbSet<Locadora> Locadoras => Set<Locadora>();
    public DbSet<Convite> Convites => Set<Convite>();
    public DbSet<CategoriaPreco> CategoriasPreco => Set<CategoriaPreco>();
    public DbSet<Carro> Carros => Set<Carro>();
    public DbSet<AlteracaoHistorico> Historico => Set<AlteracaoHistorico>();
    public DbSet<EventoOutbox> Outbox => Set<EventoOutbox>();
    public DbSet<EventoProcessado> EventosProcessados => Set<EventoProcessado>();

    // Usado nos filtros globais (HasQueryFilter): toda consulta só enxerga a locadora de quem está logado.
    // Sem sessão, não enxerga nada.
    private Guid LocadoraIdAtual => sessao.LocadoraId ?? Guid.Empty;

    // Quem corrige um dado com motivo preenche antes de salvar; vai para o histórico daquele salvamento.
    public string? MotivoAlteracao { get; set; }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);

        modelo.Entity<Locadora>(e =>
        {
            e.ToTable("locadoras", t => t.HasCheckConstraint("ck_locadoras_semanas_caucao", "semanas_caucao BETWEEN 1 AND 4 AND semanas_caucao * 2 = trunc(semanas_caucao * 2)"));
            e.HasQueryFilter(x => x.Id == LocadoraIdAtual);
            e.Property(x => x.Nome).HasMaxLength(100);
            e.Property(x => x.Cnpj).HasMaxLength(14);
            e.Property(x => x.Endereco).HasMaxLength(300);
            e.Property(x => x.SemanasCaucao).HasPrecision(3, 1).HasDefaultValue(1m);
        });

        // sem filtro global: no login e no cadastro o Identity procura o e-mail em todas as locadoras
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

        modelo.Entity<Convite>(e =>
        {
            e.ToTable("convites");
            e.HasQueryFilter(x => x.LocadoraId == LocadoraIdAtual);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.EmailNormalizado).HasMaxLength(256);
            e.HasIndex(x => x.EmailNormalizado).IsUnique(); // um e-mail só é convidado por uma locadora de cada vez
            e.HasOne<Locadora>().WithMany().HasForeignKey(x => x.LocadoraId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<CategoriaPreco>(e =>
        {
            e.ToTable("categorias_preco", t => t.HasCheckConstraint("ck_categorias_preco_precos_crescem", "0 < preco_km1250 AND preco_km1250 < preco_km1500 AND preco_km1500 < preco_livre"));
            e.HasQueryFilter(x => x.LocadoraId == LocadoraIdAtual);
            // o índice único (locadora_id, lower(nome)) está só na migration: o EF Core não mapeia índice por expressão
            e.Property(x => x.Nome).HasMaxLength(60);
            e.Property(x => x.PrecoKm1250).HasPrecision(12, 2);
            e.Property(x => x.PrecoKm1500).HasPrecision(12, 2);
            e.Property(x => x.PrecoLivre).HasPrecision(12, 2);
            e.HasOne<Locadora>().WithMany().HasForeignKey(x => x.LocadoraId).OnDelete(DeleteBehavior.Cascade);
        });

        modelo.Entity<Carro>(e =>
        {
            e.ToTable("carros", t => t.HasCheckConstraint("ck_carros_categorias_uber", "categorias_uber <@ ARRAY['X', 'COMFORT', 'BLACK']::text[]"));
            e.HasQueryFilter(x => x.LocadoraId == LocadoraIdAtual);
            e.Property(x => x.Placa).HasMaxLength(7);
            e.Property(x => x.Modelo).HasMaxLength(60);
            e.HasIndex(x => new { x.LocadoraId, x.Placa }).IsUnique();
            e.HasOne<Locadora>().WithMany().HasForeignKey(x => x.LocadoraId).OnDelete(DeleteBehavior.Cascade);
            // NO ACTION só confere no fim do comando: a exclusão da locadora apaga carros e categorias juntos
            e.HasOne(x => x.Categoria).WithMany().HasForeignKey(x => x.CategoriaId).OnDelete(DeleteBehavior.NoAction);
        });

        modelo.Entity<AlteracaoHistorico>(e =>
        {
            e.HasQueryFilter(x => x.LocadoraId == LocadoraIdAtual);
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
