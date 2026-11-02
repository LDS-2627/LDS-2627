using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Interfaces;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

public sealed class ArtigosControllerTests : IClassFixture<DockInApiFactory>
{
    private readonly DockInApiFactory _factory;

    public ArtigosControllerTests(DockInApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CT_ART_09_CriarArtigo_Devolve201Created()
    {
        // Arrange
        using var client = await CriarAdminAsync(_factory);

        var artigo = CriarArtigoResposta();

        _factory.ArtigoServiceMock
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
        var cliente = await CriarAdminAsync(_factory);

        _factory.ArtigoServiceMock
            .Setup(s => s.ObterPorIdAsync(1))
            .ReturnsAsync(CriarArtigoResposta());

        // Act
        var response = await cliente.GetAsync(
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
        using var client = await CriarAdminAsync(_factory);

        var artigoInativo = new ArtigoDto(
            "1",
            "Parafuso",
            null,
            "Unidade",
            false,
            "10",
            false);

        _factory.ArtigoServiceMock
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
        using var client = await CriarAdminAsync(_factory);

        var unidades = new[]
        {
            new UnidadeMedidaDto("Unidade", 0),
            new UnidadeMedidaDto("Caixa", 0),
            new UnidadeMedidaDto("Quilograma", 3),
            new UnidadeMedidaDto("Litro", 3)
        };

        var pagina = new Pagina<UnidadeMedidaDto>(
            unidades,
            1,
            30,
            "4");

        _factory.ArtigoServiceMock
            .Setup(s => s.ListarUnidadesAsync())
            .ReturnsAsync(pagina);

        // Act
        var response = await client.GetAsync(
            "/catalogo/unidades");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var resultado = await response.Content
            .ReadFromJsonAsync<Pagina<UnidadeMedidaDto>>();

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

    private static async Task<HttpClient> CriarAdminAsync(DockInApiFactory apiFactory)
    {
        var client = apiFactory.CreateClient();
        var token = await apiFactory.CriarTokenAsync("administrador-web");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}