using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Text;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace DockIn.Api.IntegrationTests;

public sealed class DockInApiFactory : WebApplicationFactory<Program>
{
    public Mock<IArtigoService> ArtigoServiceMock { get; } = new();

    public Mock<ILocalizacaoRepository> LocalizacaoRepositoryMock { get; } = new();

    public Mock<ILigacaoRepository> LigacaoRepositoryMock { get; } = new();

    public Mock<IArmazemRepository> ArmazemRepositoryMock { get; } = new();

    public Mock<ISaidaStock> SaidaStockMock { get; } = new();

    public Mock<IAjusteInventarioService> AjusteInventarioMock { get; } = new(MockBehavior.Strict);

    public Mock<IInventarioRepository> InventarioRepositoryMock { get; } = new(MockBehavior.Strict);

    internal const string ChaveTeste = "Chave_apenas_para_testes_I024_1234567890_ABC";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = ChaveTeste,
                ["Jwt:Issuer"] = "TesteI024",
                ["Jwt:Audience"] = "TesteI024",
                ["BootstrapAdmin:Enabled"] = "false",
                ["ConnectionStrings:DockIn"] = "Host=localhost;Database=nao_utilizada;Username=teste"
            }));
        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IArtigoService>();
            services.AddScoped<IArtigoService>(_ => ArtigoServiceMock.Object);

            services.RemoveAll<IConsultaInventario>();
            services.AddSingleton(CriarConsultaExistenciasMock()
                .Object);
            services.RemoveAll<ILocalizacaoRepository>();
            services.AddSingleton(LocalizacaoRepositoryMock.Object);
            services.RemoveAll<ILigacaoRepository>();
            services.AddSingleton(LigacaoRepositoryMock.Object);
            services.RemoveAll<IArmazemRepository>();
            services.AddSingleton(ArmazemRepositoryMock.Object);
            services.RemoveAll<ISaidaStock>();
            services.AddSingleton(SaidaStockMock.Object);
            services.RemoveAll<IAjusteInventarioService>();
            services.AddSingleton(AjusteInventarioMock.Object);
            services.RemoveAll<IInventarioRepository>();
            services.AddSingleton(InventarioRepositoryMock.Object);
            // Só a persistência é substituída; login, hashing, JWT, sessão e eventos são reais da I020.
            var hasher = new PalavraPasseService();
            var users = new Dictionary<string, Utilizador>();
            var perfis = new[]
                { Perfil.GestorStock, Perfil.GestorStock, Perfil.Operador, Perfil.Administrador, Perfil.Licitador };
            var nomes = new[]
                { "gestor-web", "gestor-mobile", "operador-mobile", "administrador-web", "licitador-web" };
            for (var i = 0; i < nomes.Length; i++)
            {
                var user = Utilizador.Criar(nomes[i], nomes[i] + "@dockin.test", perfis[i]);
                typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, (long)i + 1);
                user.SetPasswordHash(hasher.GerarHash(user, "SegredoTeste!2026"));
                users.Add(user.EmailNormalizado, user);
            }

            var repository = new Mock<IUtilizadorRepository>(MockBehavior.Strict);
            repository.Setup(repo => repo.ObterPorEmailAsync(It.IsAny<string>()))
                .ReturnsAsync((string email) => users.GetValueOrDefault(email));
            repository.Setup(repo => repo.ObterPorIdAsync(It.IsAny<long>()))
                .ReturnsAsync((long id) => users.Values.SingleOrDefault(user => user.Id == id));
            services.RemoveAll<IUtilizadorRepository>();
            services.AddSingleton(repository.Object);
        });
    }

    private static Mock<IConsultaInventario> CriarConsultaExistenciasMock()
    {
        IdentificacaoConsultaDTO[] localizacoes =
        [
            new(101, 10, "A", "Zona", true),
            new(102, 10, "B", "Rack", false),
            new(103, 10, "C", "Piso", true),
            new(104, 10, "D", "Zona", true)
        ];
        (long LocalizacaoId, ExistenciaResultado Existencia)[] existencias =
        [
            (101, new(9007199254740993, 100, "Caixas", true, 200, "L1", null, 3m, false, "Unidade", 9007199254740993)),
            (101, new(2, 101, "Farinha", true, 201, "L2", null, 1.250m, false, "Quilograma", 0)),
            (102, new(3, 100, "Caixas", true, 200, "L1", null, 0m, false, "Unidade", 0))
        ];
        (long A, long B)[] ligacoes = [(101, 102), (102, 103)];

        var mock = new Mock<IConsultaInventario>();
        mock.Setup(r => r.ObterLocalizacaoAsync(It.IsAny<long>()))
            .ReturnsAsync((long id) => localizacoes.SingleOrDefault(l => l.LocalizacaoId == id));
        mock.Setup(r => r.ObterExistenciasAsync(It.IsAny<long>(), It.IsAny<DateOnly>()))
            .ReturnsAsync((long id, DateOnly _) => existencias.Where(e => e.LocalizacaoId == id)
                .Select(e => e.Existencia)
                .ToArray());
        mock.Setup(r => r.ObterAdjacentesAsync(It.IsAny<long>(), 10))
            .ReturnsAsync((long id, long _) => ligacoes.Where(l => l.A == id || l.B == id)
                .Select(l => l.A == id ? l.B : l.A)
                .Order()
                .ToArray());
        return mock;
    }

    public async Task<string> CriarTokenAsync(string cenario)
    {
        if (cenario == "expirado")
        {
            var handler = new JwtSecurityTokenHandler();
            return handler.WriteToken(handler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = "TesteI024",
                Audience = "TesteI024",
                NotBefore = DateTime.UtcNow.AddMinutes(-10),
                Expires = DateTime.UtcNow.AddMinutes(-5),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ChaveTeste)), SecurityAlgorithms.HmacSha256)
            }));
        }

        var utilizador = cenario is "revogado" or "gestor-outra-plataforma" ? "gestor-web" : cenario;
        var plataforma = utilizador.EndsWith("mobile", StringComparison.Ordinal) ? "Mobile" : "Web";
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = utilizador + "@dockin.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = plataforma
        });
        response.EnsureSuccessStatusCode();
        var sessao = await response.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
                     ?? throw new InvalidOperationException("Login de teste sem resposta.");
        if (cenario == "revogado")
        {
            client.DefaultRequestHeaders.Authorization = new("Bearer", sessao.AccessToken);
            using var logout = await client.DeleteAsync("/auth/sessao");
            logout.EnsureSuccessStatusCode();
        }
        else if (cenario == "gestor-outra-plataforma")
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(sessao.AccessToken);
            var id = jwt.Id;
            using var scope = Services.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<ISessoesStore>();
            var atual = store.Obter(id) ?? throw new InvalidOperationException("Sessão não criada.");
            atual.Plataforma = "Outra";
            store.Criar(id, atual, DateTimeOffset.UtcNow.AddMinutes(5));
        }

        return sessao.AccessToken;
    }
}