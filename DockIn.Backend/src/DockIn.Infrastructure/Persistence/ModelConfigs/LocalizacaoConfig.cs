using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class LocalizacaoConfig : IEntityTypeConfiguration<Localizacao>
{
    public void Configure(EntityTypeBuilder<Localizacao> builder)
    {
        builder.ToTable("localizacao", table =>
        {
            table.HasCheckConstraint("ck_localizacao_codigo", "length(btrim(codigo)) > 0");
            table.HasCheckConstraint("ck_localizacao_tipo", "length(btrim(tipo)) > 0");
        });
        builder.HasKey(localizacao => localizacao.Id);
        // Chave composta usada pelas ligações para garantir que os dois extremos são do mesmo armazém.
        builder.HasAlternateKey(localizacao => new { localizacao.Id, localizacao.ArmazemId });
        builder.Property(localizacao => localizacao.Codigo)
            .UseCollation("C");
        builder.Property(localizacao => localizacao.Ativo)
            .HasColumnName("ativa");
        builder.HasIndex(localizacao => new { localizacao.ArmazemId, localizacao.Codigo })
            .IsUnique();
        builder.HasOne<Armazem>()
            .WithMany()
            .HasForeignKey(localizacao => localizacao.ArmazemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
