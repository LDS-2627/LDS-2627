using Microsoft.Extensions.DependencyInjection;

namespace DockIn.Api.Confirucao;

public static class Servicos {
    public static IServiceCollecion AddI022(this IServiceCollection services) {
        services.AddScoped<LocalizacaoService>();
        services.AddScoped<LigacaoService>();
        return services;
    }
}