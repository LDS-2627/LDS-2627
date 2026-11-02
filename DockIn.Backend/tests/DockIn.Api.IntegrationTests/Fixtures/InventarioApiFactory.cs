using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace DockIn.Api.IntegrationTests.Fixtures;

/// <summary>API, autenticação, repositórios e PostgreSQL reais; dados apenas de teste.</summary>
public sealed class InventarioApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string PalavraPasse = "SegredoTeste!2026";
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithEnvironment("TZ", "UTC").Build();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = DockInApiFactory.ChaveTeste,
                ["Jwt:Issuer"] = "TesteI030",
                ["Jwt:Audience"] = "TesteI030",
                ["BootstrapAdmin:Enabled"] = "false",
                ["ConnectionStrings:DockIn"] = _container.GetConnectionString()
            }));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    public ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(_container.GetConnectionString(), p => p.SetPostgresVersion(18, 0))
        .UseSnakeCaseNamingConvention().Options);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "DadosPesquisaInventario.sql"));
        await context.Database.ExecuteSqlRawAsync(sql);
        var hasher = new PalavraPasseService();
        (string Nome, Perfil Perfil)[] contas =
        [
            ("gestor-web", Perfil.GestorStock), ("gestor-mobile", Perfil.GestorStock),
            ("operador-mobile", Perfil.Operador), ("administrador-web", Perfil.Administrador),
            ("licitador-web", Perfil.Licitador)
        ];
        foreach (var (nome, perfil) in contas)
        {
            var user = Utilizador.Criar(nome, nome + "@i030.test", perfil);
            user.SetPasswordHash(hasher.GerarHash(user, PalavraPasse));
            context.Add(user);
        }
        await context.SaveChangesAsync();
    }

    public async Task<HttpClient> ClienteAsync(string nome)
    {
        var client = CreateClient();
        using var login = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = nome + "@i030.test",
            PalavraPasse = PalavraPasse,
            Plataforma = nome.EndsWith("mobile", StringComparison.Ordinal) ? "Mobile" : "Web"
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
            ?? throw new InvalidOperationException("Login de teste sem sessão.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _container.DisposeAsync();
    }
}
