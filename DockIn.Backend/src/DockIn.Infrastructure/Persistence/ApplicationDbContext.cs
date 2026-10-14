using DockIn.Domain.Entities;
using DockIn.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

/// <summary>
/// I019: mapeamento de 13 relações persistentes: 12 classes de domínio e o catálogo unidade_medida.
/// Requer as entidades/enums do modelo de classes m2 e o provider Npgsql EF Core 10.
/// Ajustar os dois namespaces Domain acima quando as classes forem integradas.
/// Este ficheiro configura o modelo; criar/aplicar migrations é um passo posterior.
/// </summary>

public sealed class ApplicationDbContext : DbContext
{
    private const string CatalogoUnidades = "UnidadeMedidaCatalogo";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();
    public DbSet<Armazem> Armazens => Set<Armazem>();
    public DbSet<Localizacao> Localizacoes => Set<Localizacao>();
    public DbSet<LigacaoLocalizacao> LigacoesLocalizacao => Set<LigacaoLocalizacao>();
    public DbSet<Artigo> Artigos => Set<Artigo>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<StockLocalizacao> StocksLocalizacao => Set<StockLocalizacao>();
    public DbSet<OperacaoStock> OperacoesStock => Set<OperacaoStock>();
    public DbSet<Transferencia> Transferencias => Set<Transferencia>();
    public DbSet<Licitacao> Licitacoes => Set<Licitacao>();
    public DbSet<ArtigoLicitacao> ArtigosLicitacao => Set<ArtigoLicitacao>();
    public DbSet<Proposta> Propostas => Set<Proposta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("public");

        ConfigurarUtilizador(modelBuilder);
        ConfigurarUnidadeMedida(modelBuilder);
        ConfigurarArmazem(modelBuilder);
        ConfigurarLocalizacao(modelBuilder);
        ConfigurarLigacaoLocalizacao(modelBuilder);
        ConfigurarArtigo(modelBuilder);
        ConfigurarLote(modelBuilder);
        ConfigurarStockLocalizacao(modelBuilder);
        ConfigurarOperacaoStock(modelBuilder);
        ConfigurarTransferencia(modelBuilder);
        ConfigurarLicitacao(modelBuilder);
        ConfigurarArtigoLicitacao(modelBuilder);
        ConfigurarProposta(modelBuilder);

        modelBuilder.Entity<Licitacao>().Navigation(e => e.Artigos).HasField("_artigos")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

    }

    private static void ConfigurarUtilizador(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Utilizador>();
        entity.ToTable("utilizador", table =>
        {
            table.HasCheckConstraint("ck_utilizador_perfil",
                "perfil IN ('Administrador', 'GestorStock', 'Operador', 'Licitador')");
            table.HasCheckConstraint("ck_utilizador_email",
                "email_normalizado = lower(btrim(email_normalizado)) AND email_normalizado ~ " +
                "'^[^[:space:]@]+@[^[:space:]@.]+([.][^[:space:]@.]+)+$'");
        });
        entity.HasKey(e => e.Id).HasName("pk_utilizador");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.Nome)
            .HasColumnName("nome")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.EmailNormalizado)
            .HasColumnName("email_normalizado")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.PasswordHash)
            .HasColumnName("password_hash")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Perfil)
            .HasColumnName("perfil")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Ativo)
            .HasColumnName("ativo")
            .HasColumnType("boolean")
            .IsRequired()
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        entity.HasIndex(e => e.EmailNormalizado).IsUnique().HasDatabaseName("uq_utilizador_email_normalizado");
    }


    private static void ConfigurarUnidadeMedida(ModelBuilder modelBuilder)
    {
        modelBuilder.SharedTypeEntity<Dictionary<string, object>>(CatalogoUnidades, entity =>
        {
            entity.ToTable("unidade_medida", table => table.HasCheckConstraint(
                "ck_unidade_catalogo",
                "(codigo IN ('Unidade', 'Caixa') AND casas_decimais = 0) OR " +
                "(codigo IN ('Quilograma', 'Litro') AND casas_decimais = 3)"));
            entity.IndexerProperty<UnidadeMedida>("Codigo")
                .HasColumnName("codigo").HasConversion<string>().HasColumnType("text").IsRequired();
            entity.IndexerProperty<short>("CasasDecimais")
                .HasColumnName("casas_decimais").HasColumnType("smallint").IsRequired();
            entity.HasKey("Codigo").HasName("pk_unidade_medida");
            entity.HasData(
                new { Codigo = UnidadeMedida.Unidade, CasasDecimais = (short)0 },
                new { Codigo = UnidadeMedida.Caixa, CasasDecimais = (short)0 },
                new { Codigo = UnidadeMedida.Quilograma, CasasDecimais = (short)3 },
                new { Codigo = UnidadeMedida.Litro, CasasDecimais = (short)3 });
        });
    }

    private static void ConfigurarArmazem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Armazem>();
        entity.ToTable("armazem");
        entity.HasKey(e => e.Id).HasName("pk_armazem");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.Nome)
            .HasColumnName("nome")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Descricao)
            .HasColumnName("descricao")
            .HasColumnType("text")
            .IsRequired(false);
        entity.Property(e => e.Ativo)
            .HasColumnName("ativo")
            .HasColumnType("boolean")
            .IsRequired()
            .HasDefaultValue(true)
            .ValueGeneratedNever();
    }

    private static void ConfigurarLocalizacao(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Localizacao>();
        entity.ToTable("localizacao");
        entity.HasKey(e => e.Id).HasName("pk_localizacao");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.ArmazemId)
            .HasColumnName("armazem_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.Codigo)
            .HasColumnName("codigo")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Tipo)
            .HasColumnName("tipo")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Ativa)
            .HasColumnName("ativa")
            .HasColumnType("boolean")
            .IsRequired()
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        entity.HasIndex(e => new { e.ArmazemId, e.Codigo }).IsUnique().HasDatabaseName("uq_localizacao_armazem_id_codigo");
        entity.HasAlternateKey(e => new { e.Id, e.ArmazemId }).HasName("ak_localizacao_id_armazem_id");

        entity.HasOne<Armazem>().WithMany()
            .HasForeignKey(e => e.ArmazemId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarLigacaoLocalizacao(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<LigacaoLocalizacao>();
        entity.ToTable("ligacao_localizacao", table =>
        {
            table.HasCheckConstraint("ck_ligacao_canonica",
                "localizacao_a_id < localizacao_b_id");
        });
        entity.HasKey(e => new { e.LocalizacaoAId, e.LocalizacaoBId }).HasName("pk_ligacao_localizacao");

        entity.Property(e => e.LocalizacaoAId)
            .HasColumnName("localizacao_a_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LocalizacaoBId)
            .HasColumnName("localizacao_b_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.ArmazemId)
            .HasColumnName("armazem_id")
            .HasColumnType("bigint")
            .IsRequired();

        entity.HasOne<Armazem>().WithMany()
            .HasForeignKey(e => e.ArmazemId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Localizacao>().WithMany()
            .HasForeignKey(e => new { e.LocalizacaoAId, e.ArmazemId })
            .HasPrincipalKey(e => new { e.Id, e.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Localizacao>().WithMany()
            .HasForeignKey(e => new { e.LocalizacaoBId, e.ArmazemId })
            .HasPrincipalKey(e => new { e.Id, e.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarArtigo(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Artigo>();
        entity.ToTable("artigo", table =>
        {
            table.HasCheckConstraint("ck_artigo_minimo",
                "nivel_minimo_stock >= 0 AND nivel_minimo_stock < 1000000000000000");
        });
        entity.HasKey(e => e.Id).HasName("pk_artigo");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.Nome)
            .HasColumnName("nome")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Descricao)
            .HasColumnName("descricao")
            .HasColumnType("text")
            .IsRequired(false);
        entity.Property(e => e.Unidade)
            .HasColumnName("unidade_codigo")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.NivelMinimoStock)
            .HasColumnName("nivel_minimo_stock")
            .HasPrecision(18, 3)
            .IsRequired();
        entity.Property(e => e.Ativo)
            .HasColumnName("ativo")
            .HasColumnType("boolean")
            .IsRequired()
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        entity.HasOne(CatalogoUnidades, null).WithMany()
            .HasForeignKey(nameof(Artigo.Unidade)).HasPrincipalKey("Codigo")
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_artigo_unidade");
    }

    private static void ConfigurarLote(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Lote>();
        entity.ToTable("lote");
        entity.HasKey(e => e.Id).HasName("pk_lote");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.ArtigoId)
            .HasColumnName("artigo_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.Referencia)
            .HasColumnName("referencia")
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.Validade)
            .HasColumnName("validade")
            .HasColumnType("date")
            .IsRequired(false);

        entity.HasIndex(e => new { e.ArtigoId, e.Referencia }).IsUnique().HasDatabaseName("uq_lote_artigo_id_referencia");

        entity.HasOne<Artigo>().WithMany()
            .HasForeignKey(e => e.ArtigoId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarStockLocalizacao(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StockLocalizacao>();
        entity.ToTable("stock_localizacao", table =>
        {
            table.HasCheckConstraint("ck_stock_quantidade",
                "quantidade >= 0 AND quantidade < 1000000000000000");
            table.HasCheckConstraint("ck_stock_versao",
                "versao >= 0");
        });
        entity.HasKey(e => e.Id).HasName("pk_stock_localizacao");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.LocalizacaoId)
            .HasColumnName("localizacao_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LoteId)
            .HasColumnName("lote_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.Quantidade)
            .HasColumnName("quantidade")
            .HasPrecision(18, 3)
            .IsRequired()
            .HasDefaultValue(0m)
            .ValueGeneratedNever();
        entity.Property(e => e.Versao)
            .HasColumnName("versao")
            .HasColumnType("bigint")
            .IsRequired()
            .HasDefaultValue(0L)
            .ValueGeneratedNever()
            .IsConcurrencyToken();

        entity.HasIndex(e => new { e.LocalizacaoId, e.LoteId }).IsUnique().HasDatabaseName("uq_stock_localizacao_localizacao_id_lote_id");

        entity.HasOne<Localizacao>().WithMany()
            .HasForeignKey(e => e.LocalizacaoId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Lote>().WithMany()
            .HasForeignKey(e => e.LoteId)
            .OnDelete(DeleteBehavior.Restrict);

    }

    private static void ConfigurarOperacaoStock(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OperacaoStock>();
        entity.ToTable("operacao_stock", table =>
        {
            table.HasCheckConstraint("ck_operacao_tipo",
                "tipo IN ('Entrada', 'Saida', 'Ajuste')");
            table.HasCheckConstraint("ck_operacao_transicao",
                "(tipo = 'Entrada' AND quantidade_nova > quantidade_anterior) OR (tipo = 'Saida' AND quantidade_nova < " +
                "quantidade_anterior) OR (tipo = 'Ajuste' AND quantidade_nova <> quantidade_anterior AND justificacao " +
                "IS NOT NULL AND length(trim(justificacao)) > 0)");
            table.HasCheckConstraint("ck_operacao_anterior",
                "quantidade_anterior >= 0 AND quantidade_anterior < 1000000000000000");
            table.HasCheckConstraint("ck_operacao_nova",
                "quantidade_nova >= 0 AND quantidade_nova < 1000000000000000");
        });
        entity.HasKey(e => e.Id).HasName("pk_operacao_stock");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.StockLocalizacaoId)
            .HasColumnName("stock_localizacao_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.UtilizadorId)
            .HasColumnName("utilizador_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.Tipo)
            .HasColumnName("tipo")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();
        entity.Property(e => e.QuantidadeAnterior)
            .HasColumnName("quantidade_anterior")
            .HasPrecision(18, 3)
            .IsRequired();
        entity.Property(e => e.QuantidadeNova)
            .HasColumnName("quantidade_nova")
            .HasPrecision(18, 3)
            .IsRequired();
        entity.Property(e => e.Justificacao)
            .HasColumnName("justificacao")
            .HasColumnType("text")
            .IsRequired(false);
        entity.Property(e => e.Data)
            .HasColumnName("data")
            .HasColumnType("timestamp with time zone")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        entity.HasOne<StockLocalizacao>().WithMany()
            .HasForeignKey(e => e.StockLocalizacaoId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.UtilizadorId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Ignore(e => e.Diferenca);
    }

    private static void ConfigurarTransferencia(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Transferencia>();
        entity.ToTable("transferencia", table =>
        {
            table.HasCheckConstraint("ck_transferencia_locais",
                "localizacao_origem_id <> localizacao_destino_id");
            table.HasCheckConstraint("ck_transferencia_quantidade",
                "quantidade > 0 AND quantidade < 1000000000000000");
            table.HasCheckConstraint("ck_transferencia_estado",
                "estado IN ('Pendente', 'Confirmada')");
            table.HasCheckConstraint("ck_transferencia_confirmacao",
                "(estado = 'Pendente' AND confirmada_por_id IS NULL AND data_confirmacao IS NULL) OR (estado = " +
                "'Confirmada' AND confirmada_por_id IS NOT NULL AND data_confirmacao IS NOT NULL AND data_confirmacao " +
                ">= data_planeamento)");
        });
        entity.HasKey(e => e.Id).HasName("pk_transferencia");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.ArmazemId)
            .HasColumnName("armazem_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LoteId)
            .HasColumnName("lote_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LocalizacaoOrigemId)
            .HasColumnName("localizacao_origem_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LocalizacaoDestinoId)
            .HasColumnName("localizacao_destino_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.Quantidade)
            .HasColumnName("quantidade")
            .HasPrecision(18, 3)
            .IsRequired();
        entity.Property(e => e.Estado)
            .HasColumnName("estado")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired()
            .HasDefaultValue(EstadoTransferencia.Pendente)
            .ValueGeneratedNever();
        entity.Property(e => e.PlaneadaPorId)
            .HasColumnName("planeada_por_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.ConfirmadaPorId)
            .HasColumnName("confirmada_por_id")
            .HasColumnType("bigint")
            .IsRequired(false);
        entity.Property(e => e.DataPlaneamento)
            .HasColumnName("data_planeamento")
            .HasColumnType("timestamp with time zone")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.DataConfirmacao)
            .HasColumnName("data_confirmacao")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        entity.HasOne<Armazem>().WithMany()
            .HasForeignKey(e => e.ArmazemId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Lote>().WithMany()
            .HasForeignKey(e => e.LoteId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.PlaneadaPorId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.ConfirmadaPorId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Localizacao>().WithMany()
            .HasForeignKey(e => new { e.LocalizacaoOrigemId, e.ArmazemId })
            .HasPrincipalKey(e => new { e.Id, e.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Localizacao>().WithMany()
            .HasForeignKey(e => new { e.LocalizacaoDestinoId, e.ArmazemId })
            .HasPrincipalKey(e => new { e.Id, e.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarLicitacao(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Licitacao>();
        entity.ToTable("licitacao", table =>
        {
            table.HasCheckConstraint("ck_licitacao_prazo",
                "prazo_submissao > data_criacao");
            table.HasCheckConstraint("ck_licitacao_estado",
                "estado IN ('Aberto', 'Encerrado')");
            table.HasCheckConstraint("ck_licitacao_encerramento",
                "(estado = 'Aberto' AND encerrada_por_id IS NULL AND data_encerramento IS NULL AND " +
                "justificacao_encerramento IS NULL AND proposta_selecionada_id IS NULL) OR (estado = 'Encerrado' AND " +
                "encerrada_por_id IS NOT NULL AND data_encerramento IS NOT NULL AND data_encerramento >= data_criacao " +
                "AND justificacao_encerramento IS NOT NULL AND length(trim(justificacao_encerramento)) > 0)");
        });
        entity.HasKey(e => e.Id).HasName("pk_licitacao");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.ArmazemId)
            .HasColumnName("armazem_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.CriadaPorId)
            .HasColumnName("criada_por_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.DataCriacao)
            .HasColumnName("data_criacao")
            .HasColumnType("timestamp with time zone")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.Property(e => e.PrazoSubmissao)
            .HasColumnName("prazo_submissao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        entity.Property(e => e.Estado)
            .HasColumnName("estado")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired()
            .HasDefaultValue(EstadoLicitacao.Aberto)
            .ValueGeneratedNever();
        entity.Property(e => e.EncerradaPorId)
            .HasColumnName("encerrada_por_id")
            .HasColumnType("bigint")
            .IsRequired(false);
        entity.Property(e => e.DataEncerramento)
            .HasColumnName("data_encerramento")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);
        entity.Property(e => e.JustificacaoEncerramento)
            .HasColumnName("justificacao_encerramento")
            .HasColumnType("text")
            .IsRequired(false);
        entity.Property(e => e.PropostaSelecionadaId)
            .HasColumnName("proposta_selecionada_id")
            .HasColumnType("bigint")
            .IsRequired(false);

        entity.HasOne<Armazem>().WithMany()
            .HasForeignKey(e => e.ArmazemId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.CriadaPorId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.EncerradaPorId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Proposta>().WithMany()
            .HasForeignKey(e => new { e.PropostaSelecionadaId, e.Id })
            .HasPrincipalKey(e => new { e.Id, e.LicitacaoId })
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarArtigoLicitacao(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ArtigoLicitacao>();
        entity.ToTable("artigo_licitacao", table =>
        {
            table.HasCheckConstraint("ck_artigo_licitacao_quantidade",
                "quantidade_pretendida > 0 AND quantidade_pretendida < 1000000000000000");
        });
        entity.HasKey(e => new { e.LicitacaoId, e.ArtigoId }).HasName("pk_artigo_licitacao");

        entity.Property(e => e.LicitacaoId)
            .HasColumnName("licitacao_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.ArtigoId)
            .HasColumnName("artigo_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.QuantidadePretendida)
            .HasColumnName("quantidade_pretendida")
            .HasPrecision(18, 3)
            .IsRequired();

        entity.HasOne<Licitacao>().WithMany(e => e.Artigos)
            .HasForeignKey(e => e.LicitacaoId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Artigo>().WithMany()
            .HasForeignKey(e => e.ArtigoId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigurarProposta(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Proposta>();
        entity.ToTable("proposta", table =>
        {
            table.HasCheckConstraint("ck_proposta_valor",
                "valor_total > 0 AND valor_total < 1000000000000000");
            table.HasCheckConstraint("ck_proposta_prazo",
                "prazo_entrega_dias >= 1 AND prazo_entrega_dias <= 2147483647");
        });
        entity.HasKey(e => e.Id).HasName("pk_proposta");

        entity.Property(e => e.Id)
            .HasColumnName("id")
            .HasColumnType("bigint")
            .IsRequired()
            .UseIdentityAlwaysColumn();
        entity.Property(e => e.LicitacaoId)
            .HasColumnName("licitacao_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.LicitadorId)
            .HasColumnName("licitador_id")
            .HasColumnType("bigint")
            .IsRequired();
        entity.Property(e => e.ValorTotal)
            .HasColumnName("valor_total")
            .HasPrecision(17, 2)
            .IsRequired();
        entity.Property(e => e.PrazoEntregaDias)
            .HasColumnName("prazo_entrega_dias")
            .HasColumnType("integer")
            .IsRequired();
        entity.Property(e => e.DataSubmissao)
            .HasColumnName("data_submissao")
            .HasColumnType("timestamp with time zone")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        entity.HasAlternateKey(e => new { e.Id, e.LicitacaoId }).HasName("ak_proposta_id_licitacao_id");

        entity.HasOne<Licitacao>().WithMany()
            .HasForeignKey(e => e.LicitacaoId)
            .OnDelete(DeleteBehavior.Restrict);
        entity.HasOne<Utilizador>().WithMany()
            .HasForeignKey(e => e.LicitadorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
