using DockIn.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests;

public sealed class DockInApiFactory : WebApplicationFactory<Program>
{
    public Mock<IArtigoService> ArtigoServiceMock { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IArtigoService>();

            services.AddScoped<IArtigoService>(
                _ => ArtigoServiceMock.Object);
        });
    }
}
