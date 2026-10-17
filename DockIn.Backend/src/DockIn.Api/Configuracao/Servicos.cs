using DockIn.Api.Authentication;
using DockIn.Application.Abstractions;
using DockIn.Application.Services;
using DockIn.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DockIn.Api.Configuracao;

public static class Servicos
{
    public static IServiceCollection Add(this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IConsultaExistenciasRepository, ConsultaExistenciasPostgresRepository>();
        services.AddScoped<ConsultaExistenciasService>();
        services.TryAddScoped<IValidadorSessaoConsulta>(_ => new SessaoConsultaNaoIntegrada());
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme ??= "SessaoConsulta";
            options.DefaultChallengeScheme ??= "SessaoConsulta";
            options.DefaultForbidScheme ??= "SessaoConsulta";
        }).AddScheme<AuthenticationSchemeOptions, SessaoConsultaHandler>("SessaoConsulta", _ => { });
        services.AddAuthorization(options => options.AddPolicy("GestorStock", policy =>
        {
            policy.RequireAuthenticatedUser();
            policy.RequireAssertion(context =>
                (context.User.IsInRole("GestorStock") || context.User.HasClaim("perfil", "GestorStock")) &&
                (context.User.HasClaim("plataforma", "Web") || context.User.HasClaim("plataforma", "Mobile")));
        }));
        return services;
    }
}
