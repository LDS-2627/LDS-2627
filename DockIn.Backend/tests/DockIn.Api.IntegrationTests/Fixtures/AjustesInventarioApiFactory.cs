using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace DockIn.Api.IntegrationTests.Fixtures;

/// <summary>API e persistência reais; apenas o relógio do caso de uso é fixado.</summary>
public sealed class AjustesInventarioApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly DateTimeOffset Agora = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);
    private const string PalavraPasse = "SegredoTeste!2026";
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithEnvironment("TZ", "UTC")
        .Build();

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = DockInApiFactory.ChaveTeste,
                ["Jwt:Issuer"] = "TesteI033",
                ["Jwt:Audience"] = "TesteI033",
                ["BootstrapAdmin:Enabled"] = "false",
                ["ConnectionStrings:DockIn"] = _container.GetConnectionString()
            }));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new RelogioFixo());
        });
    }

    public ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(_container.GetConnectionString(), p => p.SetPostgresVersion(18, 0))
        .UseSnakeCaseNamingConvention().Options);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _container.DisposeAsync();
    }

    public async Task<DadosAjuste> PrepararAsync()
    {
        await using var context = CreateContext();
        await context.Set<OperacaoStock>().ExecuteDeleteAsync();
        await context.StocksLocalizacao.ExecuteDeleteAsync();
        await context.Lotes.ExecuteDeleteAsync();
        await context.Localizacoes.ExecuteDeleteAsync();
        await context.Artigos.ExecuteDeleteAsync();
        await context.Armazens.ExecuteDeleteAsync();
        await context.Set<Utilizador>().ExecuteDeleteAsync();

        var operador = CriarUtilizador("operador", Perfil.Operador);
        var outro = CriarUtilizador("outro", Perfil.Operador);
        var gestor = CriarUtilizador("gestor", Perfil.GestorStock);
        var armazem = Armazem.Criar("Central", null);
        var artigo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0);
        context.AddRange(operador, outro, gestor, armazem, artigo);
        await context.SaveChangesAsync();
        var local = Localizacao.Criar(armazem.Id, "A", "Zona");
        var vazio = Localizacao.Criar(armazem.Id, "B", "Zona");
        var lote = Lote.Criar(artigo, armazem, "L", new DateOnly(2026, 10, 25), new DateOnly(2026, 10, 1));
        context.AddRange(local, vazio, lote);
        await context.SaveChangesAsync();
        var stock = StockLocalizacao.CriarVazio(local.Id, lote.Id);
        context.Add(stock);
        await context.SaveChangesAsync();
        stock.RegistarEntrada(10m, lote, artigo, operador.Id, Agora.AddDays(-2));
        artigo.Desativar();
        armazem.Inativar();
        local.Inativar();
        await context.SaveChangesAsync();
        return new DadosAjuste(local.Id, vazio.Id, lote.Id, stock.Id, operador.Id);
    }

    public async Task<HttpClient> ClienteAsync(string nome = "operador", string plataforma = "Mobile")
    {
        var client = CreateClient();
        using var login = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = nome + "@i033.test",
            PalavraPasse = PalavraPasse,
            Plataforma = plataforma
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
            ?? throw new InvalidOperationException("Login de teste sem sessão.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
        return client;
    }

    private static Utilizador CriarUtilizador(string nome, Perfil perfil)
    {
        var user = Utilizador.Criar(nome, nome + "@i033.test", perfil);
        user.SetPasswordHash(new PalavraPasseService().GerarHash(user, PalavraPasse));
        return user;
    }

    public sealed record DadosAjuste(long LocalId, long LocalVazioId, long LoteId, long StockId, long OperadorId);

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
