using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace DockIn.Infrastructure.IntegrationTests;

public class ModeloLocalizacoesTests
{
    private static LocalizacoesDbContext Contexto() => new(new DbContextOptionsBuilder<LocalizacoesDbContext>()
        .UseNpgsql("Host=localhost;Database=modelo_sem_ligacao").Options);
    [Fact]
    public void ModeloDefineUnicidadeEExtremosNoMesmoArmazem()
    {
        using var context = Contexto();
        var local = context.Model.FindEntityType(typeof(Localizacao))!;
        Assert.Contains(local.GetIndexes(), i => i.IsUnique &&
            i.Properties.Select(p => p.Name).SequenceEqual(new[] { "ArmazemId", "Codigo" }));
        var ligacao = context.Model.FindEntityType(typeof(LigacaoLocalizacao))!;
        Assert.Equal(new[] { "LocalizacaoAId", "LocalizacaoBId" }, ligacao.FindPrimaryKey()!.Properties.Select(p => p.Name));
        Assert.Equal(2, ligacao.GetForeignKeys().Count(f => f.PrincipalEntityType.ClrType == typeof(Localizacao)));
    }
    [Fact]
    public void MigrationEDescobertaSemAbrirBaseDeDados()
    {
        using var context = Contexto();
        Assert.Contains("20261017000000_CriarLocalizacoesLigacoes", context.Database.GetMigrations());
    }
}
