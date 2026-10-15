using DockIn.Application.Services;
using Microsoft.Extensions.DependencyInjection;
namespace DockIn.Api.Configuracao;

public static class ServicosI024
{
    public static IServiceCollection AddI024(this IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<ConsultaExistenciasService>();
        return services;
    }
}
