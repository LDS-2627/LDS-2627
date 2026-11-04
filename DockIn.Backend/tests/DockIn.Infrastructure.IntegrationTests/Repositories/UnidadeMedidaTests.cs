using DockIn.Infrastructure.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class UnidadeMedidaTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    [Theory]
    [Trait("TestCase", "TC-IT-ART-101")]
    [Trait("Area", "ART")]
    [InlineData("Unidade", 0)]
    [InlineData("Caixa", 0)]
    [InlineData("Quilograma", 3)]
    [InlineData("Litro", 3)]
    public async Task UnidadeMedida_ValoresDoCatalogo_TemACasasDecimaisDoModelo(string codigo, int casasDecimais)
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var resultado = await context.Database
            .SqlQuery<int>($"SELECT casas_decimais::int AS \"Value\" FROM public.unidade_medida WHERE codigo = {codigo}")
            .SingleAsync();

        // Assert
        resultado.Should().Be(casasDecimais);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-102")]
    [Trait("Area", "ART")]
    public async Task Artigo_ComUnidadeForaDoCatalogo_DeveSerRecusadoPelaBaseDeDados()
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var acao = () => context.Database.ExecuteSqlRawAsync(
            "INSERT INTO public.artigo (nome, requer_validade, unidade_codigo, nivel_minimo_stock) " +
            "VALUES ('Fora do catalogo', false, 'Metro', 0)");

        // Assert
        (await acao.Should().ThrowAsync<PostgresException>()).Which.SqlState
            .Should().Be(PostgresErrorCodes.ForeignKeyViolation);
    }
}
