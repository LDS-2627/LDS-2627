using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace DockIn.Infrastructure.IntegrationTests.Fixtures;

/// <summary>Base de dados descartável com o esquema criado pelas migrations reais.</summary>
public class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithEnvironment("TZ", "UTC")
        .Build();

    /// <summary>Ficheiro SQL em Fixtures/ aplicado depois das migrations; null para uma base vazia.</summary>
    protected virtual string? Dados => null;

    public ApplicationDbContext CreateContext()
    {
        return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_container.GetConnectionString(), postgres => postgres.SetPostgresVersion(18, 0))
            .UseSnakeCaseNamingConvention()
            .Options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();

        if (Dados is not null)
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", Dados));
            await context.Database.ExecuteSqlRawAsync(sql);
        }
    }

    /// <summary>Isola cada teste sem recriar o contentor.</summary>
    public async Task LimparAsync()
    {
        await using var context = CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE public.armazem, public.artigo, public.utilizador RESTART IDENTITY CASCADE");
    }

    public Task DisposeAsync()
    {
        return _container.DisposeAsync().AsTask();
    }
}

public sealed class ConsultaExistenciasFixture : PostgreSqlFixture
{
    protected override string Dados => "DadosConsulta.sql";
}

public sealed class PesquisaInventarioFixture : PostgreSqlFixture
{
    protected override string Dados => "DadosPesquisaInventario.sql";
}
