using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.Configurations;

public sealed class StockLeituraConfig : IEntityTypeConfiguration<StockLeitura>
{
    public void Configure(EntityTypeBuilder<StockLeitura> builder)
    {
        builder.ToTable("stock_localizacao", "public", table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.LocalizacaoId).HasColumnName("localizacao_id");
        builder.Property(e => e.LoteId).HasColumnName("lote_id");
        builder.Property(e => e.Quantidade).HasColumnName("quantidade").HasPrecision(18, 3);
        builder.Property(e => e.Versao).HasColumnName("versao");
    }
}
