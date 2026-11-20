using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Interfaces;
using DockIn.Application.Models.Consultas;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

/// <summary>
/// I087: as queries das consultas mantêm o contrato HTTP anterior e o repositório
/// passa a receber o critério construído pelo service (e não a entrada do caso de uso).
/// </summary>
[Trait("Categoria", "Integracao")]
[Trait("Area", "API")]
public sealed class ContratosConsultasHttpTests
{
    public static TheoryData<string, PesquisaExistenciasDTO> PesquisasExistencias => new()
    {
        { "/inventario/existencias", new PesquisaExistenciasDTO() },
        { "/inventario/stock", new PesquisaExistenciasDTO() },
        {
            "/inventario/existencias?armazemId=1&localizacaoId=2&artigoId=3&loteId=4&pesquisa=cx&numeroPagina=2&tamanhoPagina=100",
            new PesquisaExistenciasDTO
            {
                ArmazemId = 1, LocalizacaoId = 2, ArtigoId = 3, LoteId = 4, Pesquisa = "cx",
                NumeroPagina = 2, TamanhoPagina = 100
            }
        }
    };

    [Trait("TestCase", "TC-IT-API-47045")]
    [Theory]
    [MemberData(nameof(PesquisasExistencias))]
    public async Task ConsultarExistencias_ComOuSemQuery_EntregaAoServicoOsMesmosValoresDeAntes(
        string url, PesquisaExistenciasDTO esperado)
    {
        // Arrange
        var servico = new Mock<IPesquisaInventario>(MockBehavior.Strict);
        servico.Setup(s => s.ConsultarExistenciasAsync(esperado)).ReturnsAsync(
            new PaginaPesquisa<PesquisaExistenciaResultado>([], esperado.NumeroPagina, esperado.TamanhoPagina, 0));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteGestorWebAsync(app);

        // Act
        using var resposta = await cliente.GetAsync(url);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.ConsultarExistenciasAsync(esperado), Times.Once);
    }

    [Trait("TestCase", "TC-IT-API-47046")]
    [Theory]
    [InlineData("/inventario/artigos", 1, 30, null, null)]
    [InlineData("/inventario/artigos?numeroPagina=3&tamanhoPagina=1&pesquisa=oleo&ativo=true", 3, 1, "oleo", true)]
    public async Task PesquisarArtigos_ComOuSemQuery_EntregaAoServicoOsMesmosValoresDeAntes(
        string url, int numero, int tamanho, string? pesquisa, bool? ativo)
    {
        // Arrange
        var esperado = new FiltroArtigosDTO(numero, tamanho, pesquisa, ativo);
        var servico = new Mock<IPesquisaInventario>(MockBehavior.Strict);
        servico.Setup(s => s.PesquisarArtigosAsync(esperado))
            .ReturnsAsync(new Pagina<ArtigoDTO>([], numero, tamanho, 0));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteGestorWebAsync(app);

        // Act
        using var resposta = await cliente.GetAsync(url);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.PesquisarArtigosAsync(esperado), Times.Once);
    }

    public static TheoryData<string, CriterioStockBaixo> PesquisasStockBaixo => new()
    {
        { "/alertas/stock-baixo", new CriterioStockBaixo() },
        {
            "/alertas/stock-baixo?artigoId=7&pesquisa=%20%20Farinha%20&numeroPagina=2&tamanhoPagina=100",
            new CriterioStockBaixo { ArtigoId = 7, Pesquisa = "Farinha", NumeroPagina = 2, TamanhoPagina = 100 }
        }
    };

    [Trait("TestCase", "TC-IT-API-47047")]
    [Theory]
    [MemberData(nameof(PesquisasStockBaixo))]
    public async Task ConsultarStockBaixo_ComOuSemQuery_RepositorioRecebeCriterioConstruidoPeloServico(
        string url, CriterioStockBaixo esperado)
    {
        // Arrange
        var repositorio = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        repositorio.Setup(r => r.ConsultarAsync(It.IsAny<DateOnly>(), esperado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pagina<StockBaixoResultado>([], esperado.NumeroPagina, esperado.TamanhoPagina, 0));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, repositorio.Object);
        using var cliente = await ClienteGestorWebAsync(app);

        // Act
        using var resposta = await cliente.GetAsync(url);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        repositorio.Verify(r => r.ConsultarAsync(It.IsAny<DateOnly>(), esperado, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static WebApplicationFactory<Program> Substituir<TServico>(DockInApiFactory factory, TServico mock)
        where TServico : class
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TServico>();
            services.AddSingleton(mock);
        }));
    }

    // O login é feito na própria app substituída, porque as sessões ficam em memória em cada host.
    private static async Task<HttpClient> ClienteGestorWebAsync(WebApplicationFactory<Program> app)
    {
        var cliente = app.CreateClient();
        using var login = await cliente.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = "gestor-web@dockin.test",
            PalavraPasse = "SegredoTeste!2026",
            Plataforma = "Web"
        });
        login.EnsureSuccessStatusCode();
        var sessao = await login.Content.ReadFromJsonAsync<SessaoRespostaDTO>()
                     ?? throw new InvalidOperationException("Login de teste sem sessão.");
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sessao.AccessToken);
        return cliente;
    }
}
