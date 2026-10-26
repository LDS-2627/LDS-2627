using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using Moq;

namespace DockIn.Api.IntegrationTests;

public sealed class AjustesInventarioHttpTests(DockInApiFactory factory) : IClassFixture<DockInApiFactory>
{
    private static StringContent Json(string texto) => new(texto, Encoding.UTF8, "application/json");
    private const string Pedido = """
        {"localizacaoId":"10","loteId":"5","quantidade":"0","justificacao":"Contagem","versaoObservada":"9007199254740993"}
        """;

    private async Task<HttpClient> ClienteAsync(string? perfil = "operador-mobile")
    {
        factory.AjusteInventarioMock.Invocations.Clear();
        var client = factory.CreateClient();
        if (perfil is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.CriarTokenAsync(perfil));
        return client;
    }

    private static MovimentoStockDto Movimento() => new(9007199254740993, 77, 3, TipoOperacaoStock.Ajuste,
        0m, "Contagem", new DateTimeOffset(2026, 10, 26, 12, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    public async Task Registar_Devolve201LocalizacaoDoComprovativoEContratoComStrings()
    {
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993),
            It.IsAny<CancellationToken>())).ReturnsAsync(Movimento());
        using var client = await ClienteAsync();

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/movimentos/ajustes/9007199254740993", response.Headers.Location!.ToString());
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        Assert.Equal("9007199254740993", item.GetProperty("id").GetString());
        Assert.Equal("77", item.GetProperty("stockLocalizacaoId").GetString());
        Assert.Equal("3", item.GetProperty("utilizadorId").GetString());
        Assert.Equal("0", item.GetProperty("quantidadeResultante").GetString());
        Assert.Equal("Ajuste", item.GetProperty("tipo").GetString());
        Assert.Equal("Contagem", item.GetProperty("justificacao").GetString());
        Assert.Equal("2026-10-26T11:00:00.0000000Z", item.GetProperty("data").GetString());
        Assert.False(item.TryGetProperty("quantidadeAnterior", out _));
        Assert.False(item.TryGetProperty("versaoObservada", out _));
        factory.AjusteInventarioMock.Verify(s => s.RegistarAsync(
            new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("""{"localizacaoId":10,"loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":1,"justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":0}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1","justificacao":"C"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":"-1"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":"9223372036854775808"}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1,25","justificacao":"C","versaoObservada":"0"}""")]
    [InlineData("""{"localizacaoId":"0","loteId":"5","quantidade":"1","justificacao":"C","versaoObservada":"0"}""")]
    public async Task FormatoInvalido_Devolve400SemExecutar(string pedido)
    {
        using var client = await ClienteAsync();

        using var response = await client.PostAsync("/movimentos/ajustes", Json(pedido));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        factory.AjusteInventarioMock.Verify(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("gestor-web")]
    [InlineData("gestor-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task PerfilNaoAutorizado_Devolve403SemExecutar(string perfil)
    {
        using var client = await ClienteAsync(perfil);

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));
        using var consulta = await client.GetAsync("/movimentos/ajustes/123");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, consulta.StatusCode);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SemSessao_Devolve401()
    {
        using var client = await ClienteAsync(null);

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));
        using var consulta = await client.GetAsync("/movimentos/ajustes/123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, consulta.StatusCode);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(409)]
    [InlineData(422)]
    [InlineData(404)]
    public async Task ErroDoServico_UsaMiddlewareTransversal(int status)
    {
        Exception erro = status switch
        {
            409 => new ConflitoException("Contagem desatualizada."),
            422 => new PedidoInvalidoException("A quantidade não mudou."),
            _ => new KeyNotFoundException("Existência não encontrada.")
        };
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(erro);
        using var client = await ClienteAsync();

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        Assert.Equal(status, (int)response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("codigo", out _));
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Consulta_DevolveJustificacaoDoAjuste()
    {
        factory.AjusteInventarioMock.Setup(s => s.ObterAsync(9007199254740993, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Movimento());
        using var client = await ClienteAsync();

        using var response = await client.GetAsync("/movimentos/ajustes/9007199254740993");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Contagem", json.RootElement.GetProperty("justificacao").GetString());
    }
}
