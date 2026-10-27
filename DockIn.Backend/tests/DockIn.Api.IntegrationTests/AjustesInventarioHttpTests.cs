using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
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
        factory.InventarioRepositoryMock.Invocations.Clear();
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
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993))).ReturnsAsync(Movimento());
        var guardado = OperacaoStock.Criar(77, 3, TipoOperacaoStock.Ajuste, 0, "Contagem", Movimento().Data);
        typeof(OperacaoStock).GetProperty(nameof(OperacaoStock.Id))!.SetValue(guardado, 9007199254740993L);
        factory.InventarioRepositoryMock.Setup(r => r.ObterMovimentoAsync(9007199254740993, 3)).ReturnsAsync(guardado);
        using var client = await ClienteAsync();

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/movimentos/9007199254740993", response.Headers.Location!.ToString());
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
            new RegistarAjusteDto(10, 5, 0m, "Contagem", 9007199254740993)), Times.Once);

        using var consulta = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        using var comprovativo = JsonDocument.Parse(await consulta.Content.ReadAsStringAsync());
        Assert.Equal("Contagem", comprovativo.RootElement.GetProperty("justificacao").GetString());
        Assert.Equal("Ajuste", comprovativo.RootElement.GetProperty("tipo").GetString());
        factory.InventarioRepositoryMock.Verify(r => r.ObterMovimentoAsync(9007199254740993, 3), Times.Once);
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
        factory.AjusteInventarioMock.Verify(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>()), Times.Never);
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
        using var consulta = await client.GetAsync("/movimentos/123");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, consulta.StatusCode);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SemSessao_Devolve401()
    {
        using var client = await ClienteAsync(null);

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));
        using var consulta = await client.GetAsync("/movimentos/123");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, consulta.StatusCode);
        factory.AjusteInventarioMock.VerifyNoOtherCalls();
        factory.InventarioRepositoryMock.VerifyNoOtherCalls();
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
        factory.AjusteInventarioMock.Setup(s => s.RegistarAsync(It.IsAny<RegistarAjusteDto>()))
            .ThrowsAsync(erro);
        using var client = await ClienteAsync();

        using var response = await client.PostAsync("/movimentos/ajustes", Json(Pedido));

        Assert.Equal(status, (int)response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("codigo", out _));
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task ConsultaGeral_DeOutroOperador_Devolve404()
    {
        factory.InventarioRepositoryMock.Setup(r => r.ObterMovimentoAsync(123, 3))
            .ReturnsAsync((OperacaoStock?)null);
        using var client = await ClienteAsync();

        using var response = await client.GetAsync("/movimentos/123");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        factory.InventarioRepositoryMock.Verify(r => r.ObterMovimentoAsync(123, 3), Times.Once);
    }
}
