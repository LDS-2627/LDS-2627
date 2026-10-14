
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Persistence;

public class ApplicationDbContextTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public ApplicationDbContextTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task LigacaoPostgreSQL_DeveSerEstabelecida()
    {
        await using var context = _fixture.CreateContext();

        var resultado = await context.Database.CanConnectAsync();

        Assert.True(resultado);
    }

    [Fact]
    public void Contexto_DeveUtilizarEsquemaPublic()
    {
        using var context = _fixture.CreateContext();

        var esquema = context.Model.GetDefaultSchema();

        Assert.Equal("public", esquema);
    }

    [Fact]
    public void Contexto_DeveSerCriadoCorretamente()
    {
        using var context = _fixture.CreateContext();

        Assert.NotNull(context);
        Assert.IsType<ApplicationDbContext>(context);
    }

    [Fact]
    public async Task PostgreSQL_DeveExecutarConsulta()
    {
        await using var context = _fixture.CreateContext();

        var resultado = await context.Database
            .SqlQueryRaw<int>("SELECT 1 AS \"Value\"")
            .SingleAsync();

        Assert.Equal(1, resultado);
    }
}
