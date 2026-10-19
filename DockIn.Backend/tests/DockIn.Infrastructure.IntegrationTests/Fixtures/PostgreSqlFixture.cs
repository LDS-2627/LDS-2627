using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace DockIn.Infrastructure.IntegrationTests.Fixtures;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithDatabase("dockin_integration_tests")
        .WithUsername("dockin_test")
        .WithPassword(Guid.NewGuid().ToString("N"))
        .Build();

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_container.GetConnectionString(), postgres => postgres.SetPostgresVersion(18, 0))
            .UseSnakeCaseNamingConvention()
            .Options;

        return new ApplicationDbContext(options);
    }

    public async Task InitializeAsync()
    {
        try
        {
            await _container.StartAsync();
            await using var context = CreateContext();

            // Este esquema mínimo pertence exclusivamente ao contentor descartável de testes.
            var esquema = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "EsquemaConsulta.sql"));
            await context.Database.ExecuteSqlRawAsync(esquema);
        }
        catch
        {
            await _container.DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
