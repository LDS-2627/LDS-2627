using Microsoft.Extensions.DependencyInjection;

namespace DockIn.Api.Configuracao;

public static class Servicos {
    public static IServiceCollection AddI022(this IServiceCollection services) {
        services.AddScoped<LocalizacaoService>();
        services.AddScoped<LigacaoService>();
        return services;
    }
}