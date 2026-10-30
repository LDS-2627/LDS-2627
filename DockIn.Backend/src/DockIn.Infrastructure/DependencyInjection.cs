using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DockIn.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(ObterConnectionString(configuration), p => p.SetPostgresVersion(18, 0))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IUtilizadorRepository, UtilizadorRepository>();
        services.AddScoped<IArmazemRepository, ArmazemRepository>();
        services.AddScoped<IArtigoRepository, ArtigoRepository>();
        services.AddScoped<IEntradaStockRepository, EntradaStockRepository>();
        services.AddScoped<ILocalizacaoRepository, LocalizacaoRepository>();
        services.AddScoped<ILigacaoRepository, LigacaoRepository>();
        services.AddScoped<IConsultaExistenciasRepository, ConsultaExistenciasRepository>();
        services.AddScoped<IConsultaValidadesRepository, ConsultaValidadesRepository>();
        services.AddScoped<IConsultaStockBaixoRepository, ConsultaStockBaixoRepository>();
        services.AddScoped<IConsultaInventario, ConsultaInventario>();
        services.AddScoped<IConsultaInventarioRepository, ConsultaInventarioRepository>();
        services.AddScoped<ILicitacaoRepository, LicitacaoRepository>();
        services.AddScoped<IConsultaPropostasRepository, ConsultaPropostasRepository>();
        services.AddScoped<IInventarioRepository, InventarioRepository>();
        services.AddScoped<AdministradorInicial>();

        services.AddMemoryCache();
        services.AddScoped<IPalavraPasseService, PalavraPasseService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<ISessoesStore, SessoesStore>();
        return services;
    }

    private static string ObterConnectionString(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DockIn");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Configurar ConnectionStrings__DockIn antes de utilizar a base de dados.");
        return connectionString;
    }
}