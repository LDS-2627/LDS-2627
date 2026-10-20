using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DockIn.Infrastructure.Persistence;

// Usado apenas pelo dotnet ef, para não arrancar a Api (JWT, sessões) ao gerar migrations.
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DockIn")
            ?? throw new InvalidOperationException("Definir ConnectionStrings__DockIn antes de utilizar o dotnet ef.");

        return new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString, postgres => postgres.SetPostgresVersion(18, 0))
            .UseSnakeCaseNamingConvention()
            .Options);
    }
}
