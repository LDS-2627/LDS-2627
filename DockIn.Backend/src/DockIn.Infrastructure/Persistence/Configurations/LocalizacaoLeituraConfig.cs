using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.Configurations;

public sealed class LocalizacaoLeituraConfig : IEntityTypeConfiguration<LocalizacaoLeitura>
{
    public void Configure(EntityTypeBuilder<LocalizacaoLeitura> builder)
    {
        builder.ToTable("localizacao", "public", table => table.ExcludeFromMigrations());
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ArmazemId).HasColumnName("armazem_id");
        builder.Property(e => e.Codigo).HasColumnName("codigo");
        builder.Property(e => e.Tipo).HasColumnName("tipo");
        builder.Property(e => e.Ativa).HasColumnName("ativa");
    }
}
