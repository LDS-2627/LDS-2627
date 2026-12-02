using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.Interfaces;
using FluentAssertions;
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

    [Trait("TestCase", "TC-IT-API-47012")]
    [Fact]
    public async Task Criar_ComArtigoValido_Devolve201Created()
    {
        // Arrange
        using var client = await CriarAdminAsync(_factory);

        var artigo = CriarArtigoResposta();

        _factory.ArtigoServiceMock
            .Setup(s => s.CriarAsync(
                It.IsAny<CriarArtigoDTO>()))
            .ReturnsAsync(artigo);

        var pedido = new CriarArtigoDTO(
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
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        response.Headers.Location.Should().NotBeNull();

        var resultado =
            (await response.Content.ReadFromJsonAsync<ArtigoDTO>())!;

        resultado.Should().NotBeNull();
        resultado.Nome.Should().Be("Parafuso");
        resultado.RequerValidade.Should().BeTrue();
    }

    [Trait("TestCase", "TC-IT-API-47011")]
    [Fact]
    public async Task Obter_ComArtigoExistente_Devolve200OK()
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
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var artigo =
            (await response.Content.ReadFromJsonAsync<ArtigoDTO>())!;

        artigo.Should().NotBeNull();
        artigo.Id.Should().Be("1");
    }

    [Trait("TestCase", "TC-IT-API-47010")]
    [Fact]
    public async Task AlterarEstado_ComArtigoExistente_Devolve200OK()
    {
        // Arrange
        using var client = await CriarAdminAsync(_factory);

        var artigoInativo = new ArtigoDTO(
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
                It.IsAny<AlterarEstadoArtigoDTO>()))
            .ReturnsAsync(artigoInativo);

        // Act
        var response = await client.PutAsJsonAsync(
            "/catalogo/artigos/1/estado",
            new { ativo = false });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var resultado =
            (await response.Content.ReadFromJsonAsync<ArtigoDTO>())!;

        resultado.Should().NotBeNull();
        resultado.Ativo.Should().BeFalse();
    }

    [Trait("TestCase", "TC-IT-API-47009")]
    [Fact]
    public async Task ListarUnidades_ComCatalogoConfigurado_Devolve200OK()
    {
        // Arrange
        using var client = await CriarAdminAsync(_factory);

        var unidades = new[]
        {
            new UnidadeMedidaDTO("Unidade", 0),
            new UnidadeMedidaDTO("Caixa", 0),
            new UnidadeMedidaDTO("Quilograma", 3),
            new UnidadeMedidaDTO("Litro", 3)
        };

        var pagina = new Pagina<UnidadeMedidaDTO>(
            unidades,
            1,
            30,
            4L);

        _factory.ArtigoServiceMock
            .Setup(s => s.ListarUnidadesAsync())
            .ReturnsAsync(pagina);

        // Act
        var response = await client.GetAsync(
            "/catalogo/unidades");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var resultado = (await response.Content
            .ReadFromJsonAsync<Pagina<UnidadeMedidaDTO>>())!;

        resultado.Should().NotBeNull();
        resultado.Itens.Count().Should().Be(4);
    }

    private static ArtigoDTO CriarArtigoResposta()
    {
        return new ArtigoDTO(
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
