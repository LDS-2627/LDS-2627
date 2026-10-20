using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DockIn.Infrastructure.IntegrationTests.Persistence;

// As tabelas de stock foram criadas em SQL; o modelo EF tem de declarar exatamente o que existe na base de dados.
public sealed class EsquemaStockTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Theory]
    [InlineData(typeof(Lote), "lote")]
    [InlineData(typeof(StockLocalizacao), "stock_localizacao")]
    public async Task ConstraintsEIndicesDoModeloExistemNaBaseDeDados(Type entidade, string tabela)
    {
        await using var context = fixture.CreateContext();
        var tipo = context.GetService<IDesignTimeModel>().Model.FindEntityType(entidade)!;
        var esperados = tipo.GetKeys().Select(chave => chave.GetName()!)
            .Concat(tipo.GetForeignKeys().Select(fk => fk.GetConstraintName()!))
            .Concat(tipo.GetCheckConstraints().Select(check => check.Name!))
            .Concat(tipo.GetIndexes().Select(indice => indice.GetDatabaseName()!))
            .Order()
            .ToArray();

        var existentes = await context.Database.SqlQuery<string>($"""
            SELECT conname AS "Value" FROM pg_constraint
            WHERE conrelid = ('public.' || {tabela})::regclass AND contype <> 'n'
            UNION
            SELECT indexname FROM pg_indexes
            WHERE schemaname = 'public' AND tablename = {tabela}
            """).ToListAsync();

        Assert.Empty(esperados.Except(existentes));
        // Cada constraint única e chave primária cria um índice com o mesmo nome; não deve sobrar mais nada.
        Assert.Empty(existentes.Except(esperados));
    }
}
