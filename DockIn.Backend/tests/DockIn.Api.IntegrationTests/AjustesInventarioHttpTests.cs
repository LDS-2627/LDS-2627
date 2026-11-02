using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Api.IntegrationTests;

[Trait("Area", "API")]
[Trait("Issue", "I033")]
public sealed class AjustesInventarioHttpTests(DockInApiFactory factory) : IClassFixture<DockInApiFactory>
{
    private static StringContent Json(string texto) => new(texto, Encoding.UTF8, "application/json");
    private const string Pedido = """
        {"stockLocalizacaoId":"77","quantidade":"0","justificacao":"Contagem","versaoObservada":"9007199254740993"}
        """;

    private async Task<HttpClient> ClienteAsync(string? perfil = "operador-mobile")
    {
        factory.AjusteInventarioMock.Invocations.Clear();
        factory.InventarioRepositoryMock.Invocations.Clear();
        factory.InventarioRepositoryMock.Setup(r => r.ObterStockPorIdAsync(77))
            .ReturnsAsync(StockParaConsulta());
        var client = factory.CreateClient();
        if (perfil is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.CriarTokenAsync(perfil));
        return client;
    }

    private static StockLocalizacao StockParaConsulta()
    {
        var local = Localizacao.Criar(1, "A", "Zona");
        typeof(Localizacao).GetProperty(nameof(Localizacao.Id))!.SetValue(local, 10L);
        var artigo = Artigo.Criar("Teste", null, UnidadeMedida.Litro, false, 0);
        var lote = Lote.Criar(artigo, Armazem.Criar("Teste", null), "L", null, new DateOnly(2026, 1, 1));
        typeof(Lote).GetProperty(nameof(Lote.Id))!.SetValue(lote, 5L);
        return StockLocalizacao.CriarVazio(local, lote);
    }

    private static MovimentoStockDto Movimento() => new(9007199254740993, 77, 3, TipoOperacaoStock.Ajuste,
        0m, "Contagem", new DateTimeOffset(2026, 10, 26, 12, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    [Trait("TestCase", "TC-IT-API-3301")]
    public async Task Registar_DadosValidos_Devolve201LocationEContratoComStrings()
    {
        // Arrange
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993))).ReturnsAsync(Movimento());
        using var client = await ClienteAsync();

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/movimentos/9007199254740993");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        item.GetProperty("id").GetString().Should().Be("9007199254740993");
        item.GetProperty("stockLocalizacaoId").GetString().Should().Be("77");
        item.GetProperty("utilizadorId").GetString().Should().Be("3");
        item.GetProperty("quantidadeResultante").GetString().Should().Be("0");
        item.GetProperty("tipo").GetString().Should().Be("Ajuste");
        item.GetProperty("justificacao").GetString().Should().Be("Contagem");
        item.GetProperty("data").GetString().Should().Be("2026-10-26T11:00:00.0000000Z");
        item.TryGetProperty("quantidadeAnterior", out _).Should().BeFalse();
        item.TryGetProperty("versaoObservada", out _).Should().BeFalse();
        factory.AjusteInventarioMock.Verify(s => s.RegistarAsync(
            new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993)), Times.Once);

    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3302")]
    [InlineData("""{"stockLocalizacaoId":77,"quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":1,"justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":"1","justificacao":"C","versaoObservada":0}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":"1","justificacao":"C"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":"1","justificacao":"C","versaoObservada":"-1"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":"1","justificacao":"C","versaoObservada":"9223372036854775808"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","quantidade":"1,25","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"stockLocalizacaoId":"0","quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"stockLocalizacaoId":"77","localizacaoId":"10","quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    public async Task Registar_FormatoInvalido_Devolve400SemExecutar(string pedido)
    {
        // Arrange
        using var client = await ClienteAsync();

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes", Json(pedido));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var problema = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        problema.RootElement.GetProperty("codigo").GetString().Should().Be("PEDIDO_INVALIDO");
        problema.RootElement.GetProperty("mensagem").GetString().Should().NotBeNullOrWhiteSpace();
        problema.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        factory.AjusteInventarioMock.Verify(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>()), Times.Never);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3303")]
    [InlineData("gestor-web")]
    [InlineData("gestor-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task Registar_PerfilNaoAutorizado_Devolve403SemExecutar(string perfil)
    {
        // Arrange
        using var client = await ClienteAsync(perfil);

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3304")]
    public async Task Registar_SemSessao_Devolve401()
    {
        // Arrange
        using var client = await ClienteAsync(null);

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3307")]
    [InlineData("gestor-web")]
    [InlineData("gestor-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task Obter_PerfilNaoAutorizado_Devolve403SemConsultar(string perfil)
    {
        // Arrange
        using var client = await ClienteAsync(perfil);

        // Act
        using var response = await client.GetAsync("/movimentos/123");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3308")]
    public async Task Obter_SemSessao_Devolve401SemConsultar()
    {
        // Arrange
        using var client = await ClienteAsync(null);

        // Act
        using var response = await client.GetAsync("/movimentos/123");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3309")]
    public async Task Registar_ExistenciaInexistente_Devolve404SemExecutarAjuste()
    {
        // Arrange
        using var client = await ClienteAsync();
        factory.InventarioRepositoryMock.Setup(r => r.ObterStockPorIdAsync(9999))
            .ReturnsAsync((StockLocalizacao?)null);

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes",
            Json(Pedido.Replace("\"77\"", "\"9999\"")));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        factory.InventarioRepositoryMock.Verify(r => r.ObterStockPorIdAsync(9999), Times.Once);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
    }

    public static TheoryData<Exception, int, string> ErrosDoServico => new()
    {
        { new ConflitoException("Contagem desatualizada."), 409, "CONFLITO" },
        { new PedidoInvalidoException("A quantidade não mudou."), 422, "ENTIDADE_IMPROCESSAVEL" },
        { new KeyNotFoundException("Existência não encontrada."), 404, "NAO_ENCONTRADO" },
        { new InvalidOperationException("Npgsql: informação interna de teste"), 500, "ERRO_INTERNO" }
    };

    [Theory]
    [Trait("TestCase", "TC-IT-API-3305")]
    [MemberData(nameof(ErrosDoServico))]
    public async Task Registar_ErroDoServico_DevolveProblemaTransversal(Exception erro, int status, string codigo)
    {
        // Arrange
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>()))
            .ThrowsAsync(erro);
        using var client = await ClienteAsync();

        // Act
        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        // Assert
        ((int)response.StatusCode).Should().Be(status);
        var texto = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(texto);
        json.RootElement.GetProperty("codigo").GetString().Should().Be(codigo);
        json.RootElement.GetProperty("mensagem").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.TryGetProperty("erros", out _).Should().BeTrue();
        texto.Should().NotContain("Npgsql").And.NotContain("StackTrace").And.NotContain("informação interna");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3306")]
    public async Task Obter_MovimentoDeOutroOperador_Devolve404()
    {
        // Arrange
        factory.InventarioRepositoryMock.Setup(r => r.ObterMovimentoAsync(123, 3))
            .ReturnsAsync((OperacaoStock?)null);
        using var client = await ClienteAsync();

        // Act
        using var response = await client.GetAsync("/movimentos/123");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        factory.InventarioRepositoryMock.Verify(r => r.ObterMovimentoAsync(123, 3), Times.Once);
    }
}
