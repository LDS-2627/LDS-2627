using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

// A tabela é criada pela migration SQL CriarEntradasStock (I031).
public sealed class StockLeituraConfig : IEntityTypeConfiguration<StockLeitura>
{
    public void Configure(EntityTypeBuilder<StockLeitura> builder)
    {
        builder.ToTable("stock_localizacao", table => table.ExcludeFromMigrations());
        builder.HasKey(stock => stock.Id);
        builder.Property(stock => stock.Quantidade)
            .HasPrecision(18, 3);
    }
}
