using DockIn.Domain.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DockIn.Infrastructure.Persistence.ModelConfigs;

public sealed class UtilizadorConfig : IEntityTypeConfiguration<Utilizador>
{
    public void Configure(EntityTypeBuilder<Utilizador> builder)
    {
        builder.ToTable("utilizador");
        builder.HasKey(utilizador => utilizador.Id);
        builder.Property(utilizador => utilizador.Id)
            .ValueGeneratedOnAdd();
        builder.Property(utilizador => utilizador.Nome)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(utilizador => utilizador.EmailNormalizado)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(utilizador => utilizador.PasswordHash)
            .IsRequired();
        builder.Property(utilizador => utilizador.Perfil)
            .HasConversion<string>().HasMaxLength(30)
            .IsRequired();
        builder.Property(utilizador => utilizador.Ativo)
            .IsRequired();
        builder.HasIndex(utilizador => utilizador.EmailNormalizado)
            .IsUnique()
            .HasDatabaseName("ux_utilizador_email_normalizado");
    }
}