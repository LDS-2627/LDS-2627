using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.Configurations;

public sealed class LigacaoLeituraConfig : IEntityTypeConfiguration<LigacaoLeitura>
{
    public void Configure(EntityTypeBuilder<LigacaoLeitura> builder)
    {
        builder.ToTable("ligacao_localizacao", "public", table => table.ExcludeFromMigrations());
        builder.HasKey(e => new { e.LocalizacaoAId, e.LocalizacaoBId });
        builder.Property(e => e.LocalizacaoAId).HasColumnName("localizacao_a_id");
        builder.Property(e => e.LocalizacaoBId).HasColumnName("localizacao_b_id");
        builder.Property(e => e.ArmazemId).HasColumnName("armazem_id");
    }
}
