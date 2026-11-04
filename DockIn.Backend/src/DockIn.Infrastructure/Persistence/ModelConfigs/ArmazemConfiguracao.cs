using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class ArmazemConfiguracao
    : IEntityTypeConfiguration<Armazem>
{
    public void Configure(EntityTypeBuilder<Armazem> builder)
    {
        builder.ToTable("armazem", "public");

        builder.HasKey(armazem => armazem.Id);

        builder.Property(armazem => armazem.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(armazem => armazem.Nome)
            .HasColumnName("nome")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(armazem => armazem.Descricao)
            .HasColumnName("descricao")
            .HasColumnType("text")
            .IsRequired(false);

        builder.Property(armazem => armazem.Ativo)
            .HasColumnName("ativo")
            .HasDefaultValue(true)
            .IsRequired();
    }
}