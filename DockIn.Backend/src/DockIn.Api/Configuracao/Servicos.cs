using DockIn.Application.Abstractions;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
namespace DockIn.Api.Configuracao;

public static class Servicos
{
    public static IServiceCollection Add(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<LocalizacoesDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("DockIn");
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("Configurar ConnectionStrings__DockIn para usar a persistência PostgreSQL.");
            options.UseNpgsql(connection, p => p.SetPostgresVersion(18, 0));
        });
        services.AddScoped<ILocalizacaoRepository, LocalizacaoRepositoryPostgres>();
        services.AddScoped<ILigacaoRepository, LigacaoRepositoryPostgres>();
        services.AddScoped<IArmazemRepository, ArmazemReferenciaRepositoryPostgres>();
        services.AddScoped<LocalizacaoService>();
        services.AddScoped<LigacaoService>();
        return services;
    }
}
