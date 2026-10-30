using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

// Percurso HTTP real (login, JWT, policies, serviço, contrato); repository simulado, sem PostgreSQL.
[Trait("Issue", "I029")]
[Trait("Area", "API")]
public sealed class StockBaixoControllerTests : IDisposable
{
    private readonly DockInApiFactory factory = new();
    private readonly Mock<IConsultaStockBaixoRepository> repo = new(MockBehavior.Strict);
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public StockBaixoControllerTests()
    {
        app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IConsultaStockBaixoRepository>();
            s.AddSingleton(repo.Object);
        }));
        client = app.CreateClient();
    }

    [Theory]
    [InlineData("gestor-web", "Web")]
    [InlineData("gestor-mobile", "Mobile")]
    [Trait("TestCase", "TC-IT-API-2901")]
    public async Task Consultar_GestorAutorizado_DevolveContratoComStrings(string perfil, string plataforma)
    {
        // Arrange
        await IniciarSessaoAsync(perfil, plataforma);
        repo.Setup(x => x.ConsultarAsync(It.IsAny<DateOnly>(), It.IsAny<FiltroStockBaixoDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginaDto<StockBaixoResultado>([new(9007199254740993L, "Farinha", UnidadeMedida.Quilograma, 1.250m, 2.001m)], 1, 30, "1"));

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("1");
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(1);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(30);
        var item = json.RootElement.GetProperty("itens")[0];
        item.GetProperty("artigoId").GetString().Should().Be("9007199254740993");
        item.GetProperty("nomeArtigo").GetString().Should().Be("Farinha");
        item.GetProperty("unidade").GetString().Should().Be("Quilograma");
        item.GetProperty("totalDisponivel").GetString().Should().Be("1.25");
        item.GetProperty("nivelMinimoStock").GetString().Should().Be("2.001");
        repo.Verify(x => x.ConsultarAsync(It.IsAny<DateOnly>(), It.IsAny<FiltroStockBaixoDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("operador-mobile", "Mobile")]
    [InlineData("administrador-web", "Web")]
    [InlineData("licitador-web", "Web")]
    [Trait("TestCase", "TC-IT-API-2902")]
    public async Task Consultar_OutroPerfil_Recusa403SemConsultar(string perfil, string plataforma)
    {
        // Arrange
        await IniciarSessaoAsync(perfil, plataforma);

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-2903")]
    public async Task Consultar_SemSessao_Recusa401SemConsultar()
    {
        // Arrange
        client.DefaultRequestHeaders.Authorization = null;

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("numeroPagina=0")]
    [InlineData("tamanhoPagina=101")]
    [InlineData("artigoId=-1")]
    [InlineData("artigoId=abc")]
    [Trait("TestCase", "TC-IT-API-2904")]
    public async Task Consultar_FiltroInvalido_DevolveErroPadrao400(string filtro)
    {
        // Arrange
        await IniciarSessaoAsync("gestor-web", "Web");

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo?" + filtro);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("PEDIDO_INVALIDO");
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-2905")]
    public async Task Consultar_SemAlertas_DevolvePaginaVazia200()
    {
        // Arrange
        await IniciarSessaoAsync("gestor-web", "Web");
        repo.Setup(x => x.ConsultarAsync(It.IsAny<DateOnly>(), It.IsAny<FiltroStockBaixoDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginaDto<StockBaixoResultado>([], 1, 30, "0"));

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("0");
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(0);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-2906")]
    public async Task Consultar_DeslocamentoSuperiorAIntMaxValue_Devolve200VazioComTotal()
    {
        // Arrange
        await IniciarSessaoAsync("gestor-web", "Web");
        var filtro = new FiltroStockBaixoDto { NumeroPagina = int.MaxValue, TamanhoPagina = 100 };
        repo.Setup(x => x.ConsultarAsync(It.IsAny<DateOnly>(), filtro, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaginaDto<StockBaixoResultado>([], int.MaxValue, 100, "2"));

        // Act
        using var resposta = await client.GetAsync("/alertas/stock-baixo?numeroPagina=2147483647&tamanhoPagina=100");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(int.MaxValue);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(100);
        json.RootElement.GetProperty("total").GetString().Should().Be("2");
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(0);
        repo.VerifyAll();
    }

    private async Task IniciarSessaoAsync(string perfil, string plataforma)
    {
        using var login = await client.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = perfil + "@dockin.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = plataforma
        });
        login.EnsureSuccessStatusCode();
        var sessao = (await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>())!;
        client.DefaultRequestHeaders.Authorization = new("Bearer", sessao.AccessToken);
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
        factory.Dispose();
    }
}
