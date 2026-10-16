using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
namespace DockIn.Infrastructure.Persistence;

public sealed class LocalizacoesDbContext(DbContextOptions<LocalizacoesDbContext> options) : DbContext(options)
{
    public DbSet<Localizacao> Localizacoes => Set<Localizacao>();
    public DbSet<LigacaoLocalizacao> Ligacoes => Set<LigacaoLocalizacao>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Armazem>();
        modelBuilder.Entity<Localizacao>();
        modelBuilder.Entity<LigacaoLocalizacao>();
        modelBuilder.HasDefaultSchema("public");
        modelBuilder.HasAnnotation("ProductVersion", "10.0.4");
        modelBuilder.HasAnnotation("Relational:MaxIdentifierLength", 63);
        modelBuilder.HasAnnotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);
        modelBuilder.Entity("DockIn.Domain.Models.Armazem", b =>
        {
            b.Property<long>("ArmazemId").HasColumnName("id").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
            b.Property<string>("Nome").HasColumnName("nome").HasColumnType("text").IsRequired();
            b.Property<string>("Descricao").HasColumnName("descricao").HasColumnType("text");
            b.Property<bool>("Ativo").HasColumnName("ativo");
            b.HasKey("ArmazemId").HasName("pk_armazem");
            b.ToTable("armazem", "public", t => t.ExcludeFromMigrations());
        });
        modelBuilder.Entity("DockIn.Domain.Models.Localizacao", b =>
        {
            b.Property<long>("LocalizacaoId").HasColumnName("id").ValueGeneratedOnAdd().UseIdentityByDefaultColumn();
            b.Property<long>("ArmazemId").HasColumnName("armazem_id");
            b.Property<string>("Codigo").HasColumnName("codigo").HasColumnType("text").UseCollation("C").IsRequired();
            b.Property<string>("Tipo").HasColumnName("tipo").HasColumnType("text").IsRequired();
            b.Property<bool>("Ativo").HasColumnName("ativa");
            b.HasKey("LocalizacaoId").HasName("pk_localizacao");
            b.HasAlternateKey("LocalizacaoId", "ArmazemId").HasName("ak_localizacao_id_armazem");
            b.HasIndex("ArmazemId", "Codigo").IsUnique().HasDatabaseName("ux_localizacao_armazem_codigo");
            b.ToTable("localizacao", "public", t =>
            {
                t.HasCheckConstraint("ck_localizacao_codigo", "length(btrim(codigo)) > 0");
                t.HasCheckConstraint("ck_localizacao_tipo", "length(btrim(tipo)) > 0");
            });
        });
        modelBuilder.Entity("DockIn.Domain.Models.LigacaoLocalizacao", b =>
        {
            b.Property<long>("LocalizacaoAId").HasColumnName("localizacao_a_id");
            b.Property<long>("LocalizacaoBId").HasColumnName("localizacao_b_id");
            b.Property<long>("ArmazemId").HasColumnName("armazem_id");
            b.HasKey("LocalizacaoAId", "LocalizacaoBId").HasName("pk_ligacao_localizacao");
            b.HasIndex("ArmazemId").HasDatabaseName("ix_ligacao_armazem");
            b.HasIndex("LocalizacaoAId", "ArmazemId").HasDatabaseName("ix_ligacao_a_armazem");
            b.HasIndex("LocalizacaoBId", "ArmazemId").HasDatabaseName("ix_ligacao_b_armazem");
            b.ToTable("ligacao_localizacao", "public", t =>
                t.HasCheckConstraint("ck_ligacao_canonica", "localizacao_a_id < localizacao_b_id"));
        });
        modelBuilder.Entity("DockIn.Domain.Models.Localizacao", b =>
        {
            b.HasOne("DockIn.Domain.Models.Armazem", null).WithMany().HasForeignKey("ArmazemId")
                .HasPrincipalKey("ArmazemId").OnDelete(DeleteBehavior.Restrict).IsRequired()
                .HasConstraintName("fk_localizacao_armazem");
        });
        modelBuilder.Entity("DockIn.Domain.Models.LigacaoLocalizacao", b =>
        {
            b.HasOne("DockIn.Domain.Models.Armazem", null).WithMany().HasForeignKey("ArmazemId")
                .HasPrincipalKey("ArmazemId").OnDelete(DeleteBehavior.Restrict).IsRequired()
                .HasConstraintName("fk_ligacao_armazem");
            b.HasOne("DockIn.Domain.Models.Localizacao", null).WithMany().HasForeignKey("LocalizacaoAId", "ArmazemId")
                .HasPrincipalKey("LocalizacaoId", "ArmazemId").OnDelete(DeleteBehavior.Restrict).IsRequired()
                .HasConstraintName("fk_ligacao_origem_armazem");
            b.HasOne("DockIn.Domain.Models.Localizacao", null).WithMany().HasForeignKey("LocalizacaoBId", "ArmazemId")
                .HasPrincipalKey("LocalizacaoId", "ArmazemId").OnDelete(DeleteBehavior.Restrict).IsRequired()
                .HasConstraintName("fk_ligacao_destino_armazem");
        });
    }
}
