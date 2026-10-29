
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Interfaces;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

public class ArtigosControllerTests
{

    public Mock<IArtigoService> ArtigoServiceMock { get; } = new();

    [Fact]
    public async Task CT_ART_09_CriarArtigo_Devolve201Created()
    {
        // Arrange
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await factory.CriarTokenAsync("administrador-web"));

        var artigo = CriarArtigoResposta();

        factory.ArtigoServiceMock
            .Setup(s => s.CriarAsync(
                It.IsAny<CriarArtigoDto>()))
            .ReturnsAsync(artigo);

        var pedido = new CriarArtigoDto(
            "Parafuso",
            null,
            "Unidade",
            false,
            "10");

        // Act
        var response = await client.PostAsJsonAsync(
            "/catalogo/artigos",
            pedido);

        // Assert
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        var resultado =
            await response.Content.ReadFromJsonAsync<ArtigoDto>();

        Assert.NotNull(resultado);
        Assert.Equal("Parafuso", resultado.Nome);
        Assert.True(resultado.RequerValidade);
    }

    [Fact]
    public async Task CT_ART_13_ObterArtigo_Devolve200OK()
    {
        // Arrange
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await factory.CriarTokenAsync("administrador-web"));

        factory.ArtigoServiceMock
            .Setup(s => s.ObterPorIdAsync(1))
            .ReturnsAsync(CriarArtigoResposta());

        // Act
        var response = await client.GetAsync(
            "/catalogo/artigos/1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var artigo =
            await response.Content.ReadFromJsonAsync<ArtigoDto>();

        Assert.NotNull(artigo);
        Assert.Equal("1", artigo.Id);
    }

    [Fact]
    public async Task CT_ART_14_AlterarEstado_Devolve200OK()
    {
        // Arrange
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await factory.CriarTokenAsync("administrador-web"));

        var artigoInativo = new ArtigoDto(
            "1",
            "Parafuso",
            null,
            "Unidade",
            false,
            "10",
            false);

        factory.ArtigoServiceMock
            .Setup(s => s.AlterarEstadoAsync(
                1,
                It.IsAny<AlterarEstadoArtigoDto>()))
            .ReturnsAsync(artigoInativo);

        // Act
        var response = await client.PutAsJsonAsync(
            "/catalogo/artigos/1/estado",
            new { ativo = false });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultado =
            await response.Content.ReadFromJsonAsync<ArtigoDto>();

        Assert.NotNull(resultado);
        Assert.False(resultado.Ativo);
    }

    [Fact]
    public async Task ListarUnidades_Devolve200OK()
    {
        // Arrange
        using var factory = new DockInApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await factory.CriarTokenAsync("administrador-web"));

        var unidades = new[]
        {
            new UnidadeMedidaDto("Unidade", 0),
            new UnidadeMedidaDto("Caixa", 0),
            new UnidadeMedidaDto("Quilograma", 3),
            new UnidadeMedidaDto("Litro", 3)
        };

        var pagina = new PaginaDto<UnidadeMedidaDto>(
            unidades,
            1,
            30,
            "4");

        factory.ArtigoServiceMock
            .Setup(s => s.ListarUnidadesAsync())
            .ReturnsAsync(pagina);

        // Act
        var response = await client.GetAsync(
            "/catalogo/unidades");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultado = await response.Content
            .ReadFromJsonAsync<PaginaDto<UnidadeMedidaDto>>();

        Assert.NotNull(resultado);
        Assert.Equal(4, resultado.Itens.Count());
    }

    private static ArtigoDto CriarArtigoResposta()
    {
        return new ArtigoDto(
            "1",
            "Parafuso",
            null,
            "Unidade",
            true,
            "10",
            true);
    }
}
