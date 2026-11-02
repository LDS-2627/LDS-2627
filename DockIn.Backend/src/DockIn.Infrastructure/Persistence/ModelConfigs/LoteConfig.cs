using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

// A tabela foi criada em SQL pela CriarEntradasStock; os nomes seguem as constraints que o PostgreSQL lhe deu.
public sealed class LoteConfig : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> builder)
    {
        builder.ToTable("lote",
            table =>
            {
                table.HasCheckConstraint("lote_referencia_check",
                    "length(btrim(referencia)) > 0");
            });

        builder.HasKey(lote => lote.Id)
            .HasName("lote_pkey");

        builder.HasAlternateKey(lote => new { lote.ArtigoId, lote.Referencia })
            .HasName("ux_lote_artigo_referencia");

        builder.HasOne<Armazem>()
            .WithMany()
            .HasForeignKey(lote => lote.ArmazemId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(lote => lote.Artigo)
            .WithMany()
            .HasForeignKey(lote => lote.ArtigoId)
            .HasConstraintName("lote_artigo_id_fkey")
            .OnDelete(DeleteBehavior.NoAction);
    }
}