using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace DockIn.Api.IntegrationTests.Controllers;

public sealed class LicitacoesAbertasControllerTests : IDisposable
{
    private readonly DockInApiFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly Mock<ILicitacaoService> _service = new();

    public LicitacoesAbertasControllerTests()
    {
        _baseFactory = new DockInApiFactory();

        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILicitacaoService>();

                services.AddScoped<ILicitacaoService>(
                    _ => _service.Object);
            });
        });
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3501")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComLicitadorWeb_DeveDevolver200ComPagina()
    {
        // Arrange
        var esperado = new PaginaDto<LicitacaoPublica>(
            new[] { CriarResultado() }, 1, 30, "1");

        _service
            .Setup(s => s.ConsultarAbertasAsync(1, 30))
            .ReturnsAsync(esperado);

        using var client = await CriarClienteAsync(
            "licitador-web", "Web");

        // Act
        using var resposta = await client.GetAsync(
            "/licitacoes-abertas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        var resultado = await resposta.Content
            .ReadFromJsonAsync<PaginaDto<LicitacaoPublica>>();

        resultado.Should().BeEquivalentTo(esperado);

        _service.Verify(
            s => s.ConsultarAbertasAsync(1, 30),
            Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3502")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_ComLicitacaoAberta_DeveDevolverDetalhePublico()
    {
        // Arrange
        var esperado = CriarResultado();

        _service
            .Setup(s => s.ObterAbertaAsync(42))
            .ReturnsAsync(esperado);

        using var client = await CriarClienteAsync(
            "licitador-web", "Web");

        // Act
        using var resposta = await client.GetAsync(
            "/licitacoes-abertas/42");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        resposta.Content.Headers.ContentType!.MediaType
            .Should().Be("application/json");

        var resultado = await resposta.Content
            .ReadFromJsonAsync<LicitacaoPublica>();

        resultado.Should().BeEquivalentTo(esperado);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        json.RootElement.EnumerateObject()
            .Select(p => p.Name)
            .Should().BeEquivalentTo(new[]
            {
                "id",
                "artigoId",
                "nomeArtigo",
                "unidade",
                "quantidadePretendida",
                "prazoSubmissao",
                "estado"
            });

        _service.Verify(
            s => s.ObterAbertaAsync(42),
            Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3503")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_SemResultados_DeveDevolver200ComPaginaVazia()
    {
        // Arrange
        _service
            .Setup(s => s.ConsultarAbertasAsync(1, 30))
            .ReturnsAsync(new PaginaDto<LicitacaoPublica>(
                Array.Empty<LicitacaoPublica>(), 1, 30, "0"));

        using var client = await CriarClienteAsync(
            "licitador-web", "Web");

        // Act
        using var resposta = await client.GetAsync(
            "/licitacoes-abertas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        json.RootElement.GetProperty("itens")
            .GetArrayLength().Should().Be(0);

        json.RootElement.GetProperty("total")
            .GetString().Should().Be("0");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3504")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_SemLicitacaoAbertaCorrespondente_DeveDevolver404()
    {
        // Arrange
        _service
            .Setup(s => s.ObterAbertaAsync(42))
            .ThrowsAsync(new KeyNotFoundException(
                "A licitação aberta indicada não existe."));

        using var client = await CriarClienteAsync(
            "licitador-web", "Web");

        // Act
        using var resposta = await client.GetAsync(
            "/licitacoes-abertas/42");

        // Assert
        await VerificarProblemaAsync(
            resposta,
            HttpStatusCode.NotFound,
            "NAO_ENCONTRADO");
    }

    [Theory]
    [InlineData("/licitacoes-abertas")]
    [InlineData("/licitacoes-abertas/42")]
    [Trait("TestCase", "TC-IT-LIC-3505")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_SemAutenticacao_DeveDevolver401(
        string caminho)
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        using var resposta = await client.GetAsync(caminho);

        // Assert
        await VerificarProblemaAsync(
            resposta,
            HttpStatusCode.Unauthorized,
            "NAO_AUTENTICADO");

        resposta.Headers.WwwAuthenticate
            .Should().Contain(h => h.Scheme == "Bearer");

        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("gestor-web", "Web", "/licitacoes-abertas")]
    [InlineData("administrador-web", "Web", "/licitacoes-abertas/42")]
    [InlineData("operador-mobile", "Mobile", "/licitacoes-abertas")]
    [Trait("TestCase", "TC-IT-LIC-3506")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComPerfilNaoAutorizado_DeveDevolver403(
        string utilizador,
        string plataforma,
        string caminho)
    {
        // Arrange
        using var client = await CriarClienteAsync(
            utilizador, plataforma);

        // Act
        using var resposta = await client.GetAsync(caminho);

        // Assert
        await VerificarProblemaAsync(
            resposta,
            HttpStatusCode.Forbidden,
            "ACESSO_NEGADO");

        _service.VerifyNoOtherCalls();
    }

    private static LicitacaoPublica CriarResultado() => new(
        "42",
        "5",
        "Arroz I035",
        "Quilograma",
        "12.5",
        "2090-01-02T12:00:00Z",
        "Aberto");

    private async Task<HttpClient> CriarClienteAsync(
        string utilizador,
        string plataforma)
    {
        var client = _factory.CreateClient();

        try
        {
            // Utilizadores preparados pela DockInApiFactory existente.
            using var resposta = await client.PostAsJsonAsync(
                "/auth/sessoes",
                new
                {
                    email = $"{utilizador}@dockin.test",
                    palavraPasse = "SegredoTeste!2026",
                    plataforma
                });

            resposta.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(
                await resposta.Content.ReadAsStringAsync());

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    json.RootElement.GetProperty("accessToken")
                        .GetString()!);

            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static async Task VerificarProblemaAsync(
        HttpResponseMessage resposta,
        HttpStatusCode estado,
        string codigo)
    {
        resposta.StatusCode.Should().Be(estado);

        using var json = JsonDocument.Parse(
            await resposta.Content.ReadAsStringAsync());

        json.RootElement.GetProperty("codigo")
            .GetString().Should().Be(codigo);

        json.RootElement.GetProperty("mensagem")
            .GetString().Should().NotBeNullOrWhiteSpace();

        json.RootElement.GetProperty("traceId")
            .GetString().Should().NotBeNullOrWhiteSpace();
    }

    public void Dispose()
    {
        _factory.Dispose();
        _baseFactory.Dispose();
    }
}