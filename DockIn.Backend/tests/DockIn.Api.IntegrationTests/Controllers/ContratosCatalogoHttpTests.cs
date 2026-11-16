using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

/// <summary>
/// I087: os requests próprios da Api têm de manter o contrato HTTP anterior
/// (valores por omissão da query, obrigatórios e campos desconhecidos no JSON).
/// </summary>
[Trait("Categoria", "Integracao")]
[Trait("Area", "API")]
public sealed class ContratosCatalogoHttpTests
{
    [Trait("TestCase", "TC-IT-API-47037")]
    [Theory]
    [InlineData("/catalogo/artigos", 1, 30, null, null)]
    [InlineData("/catalogo/artigos?numeroPagina=2&tamanhoPagina=5&pesquisa=caixa&ativo=true", 2, 5, "caixa", true)]
    [InlineData("/catalogo/artigos?tamanhoPagina=100&ativo=false", 1, 100, null, false)]
    public async Task ListarArtigos_ComOuSemQuery_EntregaAoServicoOsMesmosValoresDeAntes(
        string url, int numero, int tamanho, string? pesquisa, bool? ativo)
    {
        // Arrange
        var servico = new Mock<IArtigoService>(MockBehavior.Strict);
        var esperado = new FiltroArtigosDto(numero, tamanho, pesquisa, ativo);
        servico.Setup(s => s.ListarAsync(esperado))
            .ReturnsAsync(new Pagina<ArtigoDto>([], numero, tamanho, 0));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAdministradorAsync(app);

        // Act
        using var resposta = await cliente.GetAsync(url);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.ListarAsync(esperado), Times.Once);
    }

    [Trait("TestCase", "TC-IT-API-47038")]
    [Theory]
    [InlineData("""{"nome":"Parafuso","unidade":"Unidade","nivelMinimoStock":"10"}""")]
    [InlineData("""{"nome":"Parafuso","unidade":"Unidade","requerValidade":null,"nivelMinimoStock":"10"}""")]
    [InlineData("""{"nome":"Parafuso","unidade":"Unidade","requerValidade":false,"nivelMinimoStock":"10","extra":1}""")]
    public async Task CriarArtigo_SemRequerValidadeOuComCampoDesconhecido_Devolve400SemChamarServico(string json)
    {
        // Arrange
        var servico = new Mock<IArtigoService>(MockBehavior.Strict);
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAdministradorAsync(app);
        using var corpo = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        using var resposta = await cliente.PostAsync("/catalogo/artigos", corpo);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        servico.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-IT-API-47039")]
    [Theory]
    [InlineData("/armazens", 1, 30, null, null)]
    [InlineData("/armazens?numeroPagina=3&tamanhoPagina=10&pesquisa=norte&ativo=false", 3, 10, "norte", false)]
    public async Task ListarArmazens_ComOuSemQuery_EntregaAoServicoOsMesmosValoresDeAntes(
        string url, int numero, int tamanho, string? pesquisa, bool? ativo)
    {
        // Arrange
        var servico = new Mock<IArmazemService>(MockBehavior.Strict);
        servico.Setup(s => s.ListarAsync(It.IsAny<FiltroArmazensDto>()))
            .ReturnsAsync(new Pagina<ArmazemDto>([], numero, tamanho, 0));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAdministradorAsync(app);

        // Act
        using var resposta = await cliente.GetAsync(url);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.ListarAsync(It.Is<FiltroArmazensDto>(f =>
            f.NumeroPagina == numero && f.TamanhoPagina == tamanho &&
            f.Pesquisa == pesquisa && f.Ativo == ativo)), Times.Once);
    }

    [Trait("TestCase", "TC-IT-API-47040")]
    [Fact]
    public async Task AlterarEstadoArmazem_ComAtivoNulo_EntregaNuloAoServicoQueDecideARecusa()
    {
        // Arrange
        var servico = new Mock<IArmazemService>(MockBehavior.Strict);
        servico.Setup(s => s.AlterarEstadoAsync(7, new AlterarEstadoArmazemDto(null)))
            .ReturnsAsync(new ArmazemDto("7", "Norte", null, true));
        using var factory = new DockInApiFactory();
        using var app = Substituir(factory, servico.Object);
        using var cliente = await ClienteAdministradorAsync(app);

        // Act
        using var resposta = await cliente.PutAsJsonAsync("/armazens/7/estado", new { ativo = (bool?)null });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        servico.Verify(s => s.AlterarEstadoAsync(7, new AlterarEstadoArmazemDto(null)), Times.Once);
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

    private static async Task<HttpClient> ClienteAdministradorAsync(WebApplicationFactory<Program> app)
    {
        var cliente = app.CreateClient();
        using var login = await cliente.PostAsJsonAsync("/auth/sessoes", new LoginDTO
        {
            Email = "administrador-web@dockin.test",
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
