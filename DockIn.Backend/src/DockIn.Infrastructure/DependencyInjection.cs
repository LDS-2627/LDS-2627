using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using DockIn.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DockIn.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DockIn");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Configurar ConnectionStrings__DockIn antes de utilizar a base de dados.");
            }

            options.UseNpgsql(connectionString, postgres => { postgres.SetPostgresVersion(18, 0); })
                .UseSnakeCaseNamingConvention();
        });

        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IEntradaStockRepository, EntradaStockRepository>();
        services.AddScoped<IEntradaStockService, EntradaStockService>();

        return services;
    }
}
