using DockIn.Domain.Entidades;
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

// A tabela foi criada em SQL pela CriarEntradasStock; os nomes seguem as constraints que o PostgreSQL lhe deu.
public class OperacaoStockConfig : IEntityTypeConfiguration<OperacaoStock>
{
    public void Configure(EntityTypeBuilder<OperacaoStock> builder)
    {
        builder.ToTable("operacao_stock",
            table =>
            {
                table.HasCheckConstraint("operacao_stock_quantidade_resultante_check",
                    "quantidade_resultante >= 0");
            });

        builder.HasKey(o => o.Id)
            .HasName("operacao_stock_pkey");

        builder.HasOne(o => o.StockLocalizacao)
            .WithMany()
            .HasForeignKey(o => o.StockLocalizacaoId)
            .HasConstraintName("operacao_stock_stock_localizacao_id_fkey")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Utilizador>()
            .WithMany()
            .HasForeignKey(o => o.UtilizadorId)
            .HasConstraintName("operacao_stock_utilizador_id_fkey")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(o => o.UtilizadorId)
            .HasDatabaseName("ix_operacao_stock_utilizador");

        builder.Property(o => o.Tipo)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(o => o.QuantidadeResultante)
            .HasPrecision(18, 3);
    }
}
