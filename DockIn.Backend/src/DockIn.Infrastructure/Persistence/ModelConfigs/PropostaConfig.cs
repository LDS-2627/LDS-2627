using DockIn.Domain.Entidades;
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class PropostaConfig : IEntityTypeConfiguration<Proposta>
{
    public void Configure(EntityTypeBuilder<Proposta> builder)
    {
        builder.ToTable("proposta", "public", tabela =>
        {
            tabela.HasCheckConstraint("ck_proposta_valor_total", "valor_total > 0 AND valor_total < 1000000000000000");
            tabela.HasCheckConstraint("ck_proposta_prazo_entrega_dias", "prazo_entrega_dias > 0");
        });
        builder.HasKey(p => p.Id);
        builder.HasAlternateKey(p => new { p.Id, p.LicitacaoId });
        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(p => p.LicitacaoId).HasColumnName("licitacao_id").IsRequired();
        builder.Property(p => p.LicitadorId).HasColumnName("licitador_id").IsRequired();
        builder.Property(p => p.ValorTotal).HasColumnName("valor_total").HasPrecision(17, 2).IsRequired();
        builder.Property(p => p.PrazoEntregaDias).HasColumnName("prazo_entrega_dias").IsRequired();
        builder.Property(p => p.DataSubmissao).HasColumnName("data_submissao").HasColumnType("timestamp with time zone")
            .IsRequired();
        builder.HasOne<Licitacao>().WithMany().HasForeignKey(p => p.LicitacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(p => p.LicitadorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.LicitadorId, p.DataSubmissao, p.Id });
        builder.HasIndex(p => new { p.LicitacaoId, p.DataSubmissao, p.Id });
    }
}