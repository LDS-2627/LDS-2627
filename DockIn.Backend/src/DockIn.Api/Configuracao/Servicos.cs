using DockIn.Application.Abstractions;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
namespace DockIn.Api.Configuracao;

public static class Servicos
{
    public static IServiceCollection AddI022(this IServiceCollection services, IConfiguration configuration)
    {
        var referencias = configuration.GetSection("I022:Armazens").GetChildren().Select(a =>
            (Id: long.Parse(a["Id"] ?? "0", System.Globalization.CultureInfo.InvariantCulture),
             Nome: a["Nome"] ?? "", Ativo: bool.Parse(a["Ativo"] ?? "true"))).ToArray();
        services.AddSingleton(new DadosEmMemoria(referencias));
        services.AddScoped<ILocalizacaoRepository, LocalizacaoRepository>();
        services.AddScoped<ILigacaoRepository, LigacaoRepository>();
        services.AddScoped<IArmazemRepository, ArmazemReferenciaRepository>();
        services.AddScoped<LocalizacaoService>();
        services.AddScoped<LigacaoService>();
        return services;
    }
}
