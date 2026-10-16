using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace DockIn.Infrastructure.Persistence;

public sealed class LocalizacoesDbContextFactory : IDesignTimeDbContextFactory<LocalizacoesDbContext>
{
    public LocalizacoesDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DockIn");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Definir ConnectionStrings__DockIn antes de utilizar as migrations I022.");
        var options = new DbContextOptionsBuilder<LocalizacoesDbContext>()
            .UseNpgsql(connection, p => p.SetPostgresVersion(18, 0)).Options;
        return new LocalizacoesDbContext(options);
    }
}
