using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class LigacaoLocalizacaoConfig : IEntityTypeConfiguration<LigacaoLocalizacao>
{
    public void Configure(EntityTypeBuilder<LigacaoLocalizacao> builder)
    {
        builder.ToTable("ligacao_localizacao", table =>
            table.HasCheckConstraint("ck_ligacao_canonica", "localizacao_a_id < localizacao_b_id"));
        builder.HasKey(ligacao => new { ligacao.LocalizacaoAId, ligacao.LocalizacaoBId });
        builder.HasOne<Localizacao>()
            .WithMany()
            .HasForeignKey(ligacao => new { ligacao.LocalizacaoAId, ligacao.ArmazemId })
            .HasPrincipalKey(localizacao => new { localizacao.Id, localizacao.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Localizacao>()
            .WithMany()
            .HasForeignKey(ligacao => new { ligacao.LocalizacaoBId, ligacao.ArmazemId })
            .HasPrincipalKey(localizacao => new { localizacao.Id, localizacao.ArmazemId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
