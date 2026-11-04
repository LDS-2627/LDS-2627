using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace DockIn.Api.IntegrationTests.Fixtures;

// Pipeline HTTP, sessões, autorização, serviços, consultas e PostgreSQL reais.
public sealed class HistoricoLicitacoesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18-alpine")
        .WithEnvironment("TZ", "UTC").Build();
    public long SelecionadaId { get; private set; }
    public long SemSelecaoId { get; private set; }
    public long OutraSelecionadaId { get; private set; }
    public long AbertaId { get; private set; }
    public long AlheiaId { get; private set; }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = DockInApiFactory.ChaveTeste,
            ["Jwt:Issuer"] = "TesteI038",
            ["Jwt:Audience"] = "TesteI038",
            ["BootstrapAdmin:Enabled"] = "false",
            ["ConnectionStrings:DockIn"] = container.GetConnectionString()
        }));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(container.GetConnectionString(), p => p.SetPostgresVersion(18, 0))
            .UseSnakeCaseNamingConvention().Options);
        await context.Database.MigrateAsync();
        var hasher = new PalavraPasseService();
        var contas = new Dictionary<string, Utilizador>();
        (string Nome, Perfil Perfil)[] perfis =
        [
            ("gestor-web", Perfil.GestorStock), ("outro-gestor-web", Perfil.GestorStock),
            ("gestor-mobile", Perfil.GestorStock), ("operador-mobile", Perfil.Operador),
            ("administrador-web", Perfil.Administrador), ("licitador-web", Perfil.Licitador),
            ("outro-licitador-web", Perfil.Licitador), ("licitador-mobile", Perfil.Licitador),
            ("sem-participacoes-web", Perfil.Licitador)
        ];
        foreach (var (nome, perfil) in perfis)
        {
            var conta = Utilizador.Criar(nome, nome + "@i038.test", perfil);
            conta.SetPasswordHash(hasher.GerarHash(conta, "SegredoTeste!2026"));
            contas.Add(nome, conta);
            context.Add(conta);
        }
        var artigo = Artigo.Criar("Artigo I038", null, UnidadeMedida.Unidade, false, 0m);
        context.Add(artigo);
        await context.SaveChangesAsync();
        var agora = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        var gestor = contas["gestor-web"].Id;
        var proprio = contas["licitador-web"].Id;
        var outro = contas["outro-licitador-web"].Id;
        var selecionada = Licitacao.Criar(artigo.Id, artigo.Unidade, 10m, gestor, agora, agora.AddDays(1));
        var semSelecao = Licitacao.Criar(artigo.Id, artigo.Unidade, 20m, gestor, agora, agora.AddDays(1));
        var outraSelecionada = Licitacao.Criar(artigo.Id, artigo.Unidade, 30m, gestor, agora, agora.AddDays(1));
        var aberta = Licitacao.Criar(artigo.Id, artigo.Unidade, 40m, gestor, agora, agora.AddDays(1));
        var alheia = Licitacao.Criar(artigo.Id, artigo.Unidade, 50m, gestor, agora, agora.AddDays(1));
        context.AddRange(selecionada, semSelecao, outraSelecionada, aberta, alheia);
        await context.SaveChangesAsync();
        var vencedora = selecionada.ReceberProposta(proprio, 100m, 1, agora);
        var concorrente = outraSelecionada.ReceberProposta(outro, 90m, 2, agora);
        context.AddRange(vencedora, concorrente,
            selecionada.ReceberProposta(proprio, 110m, 2, agora),
            selecionada.ReceberProposta(outro, 120m, 3, agora),
            semSelecao.ReceberProposta(proprio, 200m, 4, agora),
            outraSelecionada.ReceberProposta(proprio, 210m, 5, agora),
            aberta.ReceberProposta(proprio, 300m, 6, agora),
            alheia.ReceberProposta(outro, 400m, 7, agora));
        await context.SaveChangesAsync();
        selecionada.Encerrar(vencedora, "Justificação interna reservada", gestor, agora.AddHours(1));
        semSelecao.Encerrar(null, "Sem seleção", gestor, agora.AddHours(1));
        outraSelecionada.Encerrar(concorrente, "Decisão interna", gestor, agora.AddHours(1));
        alheia.Encerrar(null, "Participação alheia", gestor, agora.AddHours(1));
        await context.SaveChangesAsync();
        SelecionadaId = selecionada.Id;
        SemSelecaoId = semSelecao.Id;
        OutraSelecionadaId = outraSelecionada.Id;
        AbertaId = aberta.Id;
        AlheiaId = alheia.Id;
    }

    public async Task<HttpClient> ClienteAsync(string nome)
    {
        var client = CreateClient();
        using var login = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = nome + "@i038.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = nome.EndsWith("mobile", StringComparison.Ordinal) ? "Mobile" : "Web"
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
            ?? throw new InvalidOperationException("Login sem sessão.");
        client.DefaultRequestHeaders.Authorization = new("Bearer", sessao.AccessToken);
        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await container.DisposeAsync();
    }
}
