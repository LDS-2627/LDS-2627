using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

// A tabela foi criada em SQL pela CriarEntradasStock; os nomes seguem as constraints que o PostgreSQL lhe deu.
public sealed class StockLocalizacaoConfig : IEntityTypeConfiguration<StockLocalizacao>
{
    public void Configure(EntityTypeBuilder<StockLocalizacao> builder)
    {
        builder.ToTable("stock_localizacao", table =>
        {
            table.HasCheckConstraint("stock_localizacao_quantidade_check", "quantidade >= 0");
            table.HasCheckConstraint("stock_localizacao_versao_check", "versao >= 0");
        });

        builder.HasKey(stock => stock.Id)
            .HasName("stock_localizacao_pkey");

        builder.HasAlternateKey(stock => new { stock.LocalizacaoId, stock.LoteId })
            .HasName("ux_stock_localizacao_lote");

        builder.Property(stock => stock.Quantidade)
            .HasPrecision(18, 3);

        builder.Property(stock => stock.Versao)
            .HasDefaultValue(0L)
            .IsConcurrencyToken();

        builder.HasOne(stock => stock.Localizacao)
            .WithMany()
            .HasForeignKey(stock => stock.LocalizacaoId)
            .HasConstraintName("stock_localizacao_localizacao_id_fkey")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(stock => stock.Lote)
            .WithMany()
            .HasForeignKey(stock => stock.LoteId)
            .HasConstraintName("stock_localizacao_lote_id_fkey")
            .OnDelete(DeleteBehavior.NoAction);
    }
}