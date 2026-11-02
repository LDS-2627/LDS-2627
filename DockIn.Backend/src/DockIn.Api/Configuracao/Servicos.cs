using DockIn.Api.Authentication;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Application.Servicos;

namespace DockIn.Api.Configuracao;

public static class Servicos
{
    public static IServiceCollection AddAplicacao(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();
        services.AddScoped<IAutorizacao, AutorizacaoAtual>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUtilizadorServico, UtilizadorServico>();
        services.AddScoped<IArmazemService, ArmazemService>();
        services.AddScoped<IArtigoService, ArtigoService>();
        services.AddScoped<ILicitacaoService, LicitacaoService>();
        services.AddScoped<SubmeterProposta>();
        services.AddScoped<ConsultaPropostas>();
        services.AddScoped<IEntradaStockService, EntradaStockService>();
        services.AddScoped<ConsultaExistenciasService>();
        services.AddScoped<IPesquisaInventario, ConsultaInventarioService>();
        services.AddScoped<ConsultaValidadesService>();
        services.AddScoped<ConsultaStockBaixoService>();
        services.AddScoped<LocalizacaoService>();
        services.AddScoped<LigacaoService>();
        services.AddScoped<ISaidaStock, SaidaService>();
        services.AddScoped<IAjusteInventarioService, AjusteInventarioService>();

        services.AddScoped<IAlocacaoStock, AlocacaoStock>();

        return services;
    }
}