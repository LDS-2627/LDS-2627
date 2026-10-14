using DockIn.Domain;
using Microsoft.EntityFrameworkCore;
namespace DockIn.Infrastructure;

public sealed class DockInContext(DbContextOptions<DockInContext> options) : DbContext(options)
{
    public DbSet<Armazem> Armazens => Set<Armazem>();
    public DbSet<Localizacao> Localizacoes => Set<Localizacao>();
    public DbSet<LigacaoLocalizacao> Ligacoes => Set<LigacaoLocalizacao>();
    protected override void OnModelCreating(ModelBuilder m)
    {
        var a = m.Entity<Armazem>(); a.ToTable("armazem"); a.HasKey(x => x.Id);
        a.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        a.Property(x => x.Nome).HasColumnName("nome").IsRequired();
        a.Property(x => x.Descricao).HasColumnName("descricao");
        a.Property(x => x.Ativo).HasColumnName("ativo");
        var l = m.Entity<Localizacao>();
        l.ToTable("localizacao", t => {
            t.HasCheckConstraint("ck_localizacao_codigo", "codigo = btrim(codigo) AND length(codigo) > 0");
            t.HasCheckConstraint("ck_localizacao_tipo", "tipo = btrim(tipo) AND length(tipo) > 0");
        });
        l.HasKey(x => x.Id); l.HasAlternateKey(x => new { x.Id, x.ArmazemId });
        l.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        l.Property(x => x.ArmazemId).HasColumnName("armazem_id");
        l.Property(x => x.Codigo).HasColumnName("codigo").UseCollation("C").IsRequired();
        l.Property(x => x.Tipo).HasColumnName("tipo").IsRequired();
        l.Property(x => x.Ativa).HasColumnName("ativa");
        l.HasIndex(x => new { x.ArmazemId, x.Codigo }).IsUnique().HasDatabaseName("uq_localizacao_codigo");
        l.HasOne<Armazem>().WithMany().HasForeignKey(x => x.ArmazemId).OnDelete(DeleteBehavior.Restrict);
        var g = m.Entity<LigacaoLocalizacao>();
        g.ToTable("ligacao_localizacao", t => t.HasCheckConstraint("ck_ligacao_canonica", "localizacao_a_id < localizacao_b_id"));
        g.HasKey(x => new { x.LocalizacaoAId, x.LocalizacaoBId });
        g.Property(x => x.ArmazemId).HasColumnName("armazem_id");
        g.Property(x => x.LocalizacaoAId).HasColumnName("localizacao_a_id");
        g.Property(x => x.LocalizacaoBId).HasColumnName("localizacao_b_id");
        g.HasOne<Armazem>().WithMany().HasForeignKey(x => x.ArmazemId).OnDelete(DeleteBehavior.Restrict);
        g.HasOne<Localizacao>().WithMany().HasForeignKey(x => new { x.LocalizacaoAId, x.ArmazemId })
            .HasPrincipalKey(x => new { x.Id, x.ArmazemId }).OnDelete(DeleteBehavior.Restrict);
        g.HasOne<Localizacao>().WithMany().HasForeignKey(x => new { x.LocalizacaoBId, x.ArmazemId })
            .HasPrincipalKey(x => new { x.Id, x.ArmazemId }).OnDelete(DeleteBehavior.Restrict);
    }
}
