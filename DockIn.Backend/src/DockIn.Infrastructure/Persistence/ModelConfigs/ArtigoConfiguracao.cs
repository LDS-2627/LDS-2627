
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class ArtigoConfiguracao
    : IEntityTypeConfiguration<Artigo>
{
    public void Configure(EntityTypeBuilder<Artigo> builder)
    {
        builder.ToTable("artigo", "public");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.Nome)
            .HasColumnName("nome")
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.Descricao)
            .HasColumnName("descricao")
            .HasMaxLength(500);

        builder.Property(a => a.Unidade)
            .HasColumnName("unidade_codigo")
            .HasConversion<string>()
            .IsRequired();

        builder.Property(a => a.RequerValidade)
            .HasColumnName("requer_validade")
            .IsRequired();

        builder.Property(a => a.NivelMinimoStock)
            .HasColumnName("nivel_minimo_stock")
            .HasPrecision(18, 3)
            .IsRequired();

        builder.Property(a => a.Ativo)
            .HasColumnName("ativo")
            .HasDefaultValue(true)
            .IsRequired();

        builder.HasIndex(a => a.Nome);
    }
}
