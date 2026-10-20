using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class ArtigoConfig : IEntityTypeConfiguration<Artigo>
{
    public void Configure(EntityTypeBuilder<Artigo> builder)
    {
        builder.ToTable("artigo");
        builder.HasKey(artigo => artigo.Id);
        builder.Property(artigo => artigo.Nome)
            .HasMaxLength(150);
        builder.Property(artigo => artigo.Descricao)
            .HasMaxLength(500);
        builder.Property(artigo => artigo.Unidade)
            .HasColumnName("unidade_codigo")
            .HasConversion<string>();
        builder.Property(artigo => artigo.NivelMinimoStock)
            .HasPrecision(18, 3);
        builder.HasIndex(artigo => artigo.Nome);
    }
}
