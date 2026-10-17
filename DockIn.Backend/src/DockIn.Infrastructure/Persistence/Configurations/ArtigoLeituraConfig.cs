using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.Configurations;

public sealed class ArtigoLeituraConfig : IEntityTypeConfiguration<ArtigoLeitura>
{
    public void Configure(EntityTypeBuilder<ArtigoLeitura> builder)
    {
        builder.ToTable("artigo", "public", table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.Nome).HasColumnName("nome");
        builder.Property(e => e.Ativo).HasColumnName("ativo");
        builder.Property(e => e.UnidadeCodigo).HasColumnName("unidade_codigo");
    }
}
