using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DockIn.Api.IntegrationTests;

public sealed class DockInApiFactory : WebApplicationFactory<Program>
{
    // Expõe a instância em memória acedida por factory.Repo nos testes
    public RepositorioMemoria Repo { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Substitui o repositório da base de dados real pelo repositório em memória
            services.RemoveAll<IUtilizadorRepository>();
            services.AddSingleton<IUtilizadorRepository>(Repo);
        });
    }
}