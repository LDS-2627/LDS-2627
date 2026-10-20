using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

// A tabela é criada pela migration SQL CriarEntradasStock (I031).
public sealed class LoteLeituraConfig : IEntityTypeConfiguration<LoteLeitura>
{
    public void Configure(EntityTypeBuilder<LoteLeitura> builder)
    {
        builder.ToTable("lote", table => table.ExcludeFromMigrations());
        builder.HasKey(lote => lote.Id);
    }
}
