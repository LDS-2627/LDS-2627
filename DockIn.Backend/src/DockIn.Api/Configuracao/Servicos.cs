using DockIn.Api.Authentication;
using DockIn.Application.Abstractions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Application.Services;
using DockIn.Application.Servicos;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DockIn.Api.Configuracao;

public static class Servicos
{
    public static IServiceCollection Add(this IServiceCollection services)
    {
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<IAutorizacao, AutorizacaoAtual>();
        services.AddScoped<IConsultaExistenciasRepository, ConsultaExistenciasPostgresRepository>();
        services.AddScoped<ConsultaExistenciasService>();

        // Componentes comuns da I020; a I024 não implementa sessões ou tokens próprios.
        services.AddMemoryCache();
        services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
        services.AddScoped<IPalavraPasseService, PalavraPasseService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ISessoesStore, SessoesStore>();
        services.AddScoped<IAuthService, AuthService>();

        // Funcionalidades já presentes neste ZIP, sem alterar os respetivos serviços.
        services.AddScoped<IArmazemRepository, ArmazemRepository>();
        services.AddScoped<IArmazemService, ArmazemService>();
        services.AddScoped<IEntradaStockRepository, EntradaStockRepository>();
        services.AddScoped<IOperadorEntradaAtual, OperadorEntradaHttp>();
        services.AddScoped<IEntradaStockService, EntradaStockService>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy("GestorStock", policy => policy.RequireAuthenticatedUser()
                .RequireRole("GestorStock").RequireClaim("plataforma", "Web", "Mobile"));
            options.AddPolicy("OperadorMobile", policy => policy.RequireAuthenticatedUser()
                .RequireRole("Operador").RequireClaim("plataforma", "Mobile"));
        });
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
