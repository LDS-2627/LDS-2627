using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ArtigoModeloTests
{
    [Fact]
    public void RequerValidade_MapeadoSemDefaultEMigrationSincronizada()
    {
        using var context = CriarContexto();
        var propriedade = context.Model.FindEntityType(typeof(Artigo))!
            .FindProperty(nameof(Artigo.RequerValidade))!;

        Assert.Equal("requer_validade", propriedade.GetColumnName());
        Assert.False(propriedade.IsNullable);
        Assert.Null(propriedade.FindAnnotation(RelationalAnnotationNames.DefaultValue));
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Migration_PreencheArtigosExistentesAntesDeExigirColuna()
    {
        using var context = CriarContexto();
        var sql = context.GetService<IMigrator>().GenerateScript(
            "20261024020752_MovimentoComQuantidadeResultante",
            "20261025180000_AdicionarRequerValidadeArtigo");

        Assert.Contains("ADD requer_validade boolean", sql);
        var preencher = sql.IndexOf("UPDATE public.artigo SET requer_validade = false;", StringComparison.Ordinal);
        var obrigatoria = sql.IndexOf("ALTER COLUMN requer_validade SET NOT NULL", StringComparison.Ordinal);
        Assert.True(preencher >= 0 && obrigatoria > preencher);
        Assert.DoesNotContain("DEFAULT false", sql);
    }

    private static ApplicationDbContext CriarContexto() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=nao_utilizada;Username=teste", p => p.SetPostgresVersion(18, 0))
            .UseSnakeCaseNamingConvention()
            .Options);
}
