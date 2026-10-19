using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.Configurations;

public sealed class LoteLeituraConfig : IEntityTypeConfiguration<LoteLeitura>
{
    public void Configure(EntityTypeBuilder<LoteLeitura> builder)
    {
        builder.ToTable("lote", "public", table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ArtigoId).HasColumnName("artigo_id");
        builder.Property(e => e.Referencia).HasColumnName("referencia");
        builder.Property(e => e.Validade).HasColumnName("validade");
    }
}
