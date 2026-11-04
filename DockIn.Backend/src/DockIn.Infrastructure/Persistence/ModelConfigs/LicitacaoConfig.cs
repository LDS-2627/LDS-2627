using DockIn.Domain.Entidades;
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class LicitacaoConfig : IEntityTypeConfiguration<Licitacao>
{
    public void Configure(EntityTypeBuilder<Licitacao> builder)
    {
        builder.ToTable("licitacao", "public", tabela =>
        {
            tabela.HasCheckConstraint(
                "ck_licitacao_quantidade_pretendida",
                "quantidade_pretendida > 0 " +
                "AND quantidade_pretendida < 1000000000000000");

            tabela.HasCheckConstraint(
                "ck_licitacao_prazo_submissao",
                "prazo_submissao > data_criacao");

            tabela.HasCheckConstraint(
                "ck_licitacao_estado",
                "estado IN ('Aberto', 'Encerrado')");
        });

        builder.HasKey(licitacao => licitacao.Id);

        builder.Property(licitacao => licitacao.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd()
            .UseIdentityByDefaultColumn();

        builder.Property(licitacao => licitacao.ArtigoId)
            .HasColumnName("artigo_id")
            .IsRequired();

        builder.Property(licitacao => licitacao.QuantidadePretendida)
            .HasColumnName("quantidade_pretendida")
            .HasPrecision(18, 3)
            .IsRequired();

        builder.Property(licitacao => licitacao.CriadaPorId)
            .HasColumnName("criada_por_id")
            .IsRequired();

        builder.Property(licitacao => licitacao.DataCriacao)
            .HasColumnName("data_criacao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(licitacao => licitacao.PrazoSubmissao)
            .HasColumnName("prazo_submissao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(licitacao => licitacao.Estado)
            .HasColumnName("estado")
            .HasConversion<string>()
            .IsRequired();

        builder.HasOne<Artigo>(l => l.Artigo)
            .WithMany()
            .HasForeignKey(licitacao => licitacao.ArtigoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Utilizador>()
            .WithMany()
            .HasForeignKey(licitacao => licitacao.CriadaPorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(licitacao => licitacao.EncerradaPorId)
            .HasColumnName("encerrada_por_id")
            .IsRequired(false);

        builder.Property(licitacao => licitacao.DataEncerramento)
            .HasColumnName("data_encerramento")
            .HasColumnType("timestamp with time zone")
            .IsRequired(false);

        builder.Property(licitacao => licitacao.JustificacaoEncerramento)
            .HasColumnName("justificacao_encerramento")
            .IsRequired(false);

        builder.Property(licitacao => licitacao.PropostaSelecionadaId)
            .HasColumnName("proposta_selecionada_id")
            .IsRequired(false);

        builder.HasOne<Utilizador>()
            .WithMany()
            .HasForeignKey(licitacao => licitacao.EncerradaPorId)
            .OnDelete(DeleteBehavior.Restrict);

        // A FK composta impede selecionar uma proposta de outra licitação.
        builder.HasOne<Proposta>()
            .WithMany()
            .HasForeignKey(licitacao => new { licitacao.PropostaSelecionadaId, licitacao.Id })
            .HasPrincipalKey(proposta => new { proposta.Id, proposta.LicitacaoId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}