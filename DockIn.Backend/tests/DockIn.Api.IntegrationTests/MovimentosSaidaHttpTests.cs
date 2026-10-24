using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using Moq;

namespace DockIn.Api.IntegrationTests;

// Contrato HTTP de POST /movimentos/saidas (documentação da API §1.1, §8 e §11).
public sealed class MovimentosSaidaHttpTests(DockInApiFactory factory) : IClassFixture<DockInApiFactory>
{
    private async Task<HttpClient> Operador()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await factory.CriarTokenAsync("operador-mobile"));
        return client;
    }

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    [Fact]
    public async Task PedidoComStrings_DevolveMovimentoComIdsEQuantidadeEmString()
    {
        factory.SaidaStockMock.Setup(s => s.RegistarSaidaAsync(new RegistarSaidaDto(2.5m, 5, 10)))
            .ReturnsAsync(new MovimentoStockDto(9007199254740993, 77, 3, TipoOperacaoStock.Saida, 10m, null,
                new DateTimeOffset(2026, 10, 24, 11, 0, 0, TimeSpan.FromHours(1))));
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas",
            Json("""{"localizacaoId":"10","loteId":"5","quantidade":"2.500"}"""));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/movimentos/9007199254740993", response.Headers.Location!.ToString());
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var movimento = json.RootElement;
        Assert.Equal("9007199254740993", movimento.GetProperty("id").GetString());
        Assert.Equal("77", movimento.GetProperty("stockLocalizacaoId").GetString());
        Assert.Equal("3", movimento.GetProperty("utilizadorId").GetString());
        Assert.Equal("Saida", movimento.GetProperty("tipo").GetString());
        Assert.Equal("10", movimento.GetProperty("quantidadeResultante").GetString());
        Assert.Equal("2026-10-24T10:00:00.0000000Z", movimento.GetProperty("data").GetString());
    }

    [Fact]
    public async Task StockInsuficiente_Devolve409()
    {
        factory.SaidaStockMock.Setup(s => s.RegistarSaidaAsync(new RegistarSaidaDto(101m, 5, 10)))
            .ThrowsAsync(new ConflitoException("A quantidade é superior à disponível nesta localização."));
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas",
            Json("""{"localizacaoId":"10","loteId":"5","quantidade":"101"}"""));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CONFLITO", json.RootElement.GetProperty("codigo").GetString());
    }

    [Theory]
    [InlineData("""{"localizacaoId":10,"loteId":5,"quantidade":1}""")]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1,5"}""")]
    [InlineData("""{"localizacaoId":"abc","loteId":"5","quantidade":"1"}""")]
    public async Task IdsOuQuantidadeForaDoFormatoString_Devolve400SemRegistar(string corpo)
    {
        factory.SaidaStockMock.Invocations.Clear();
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas", Json(corpo));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        factory.SaidaStockMock.Verify(s => s.RegistarSaidaAsync(It.IsAny<RegistarSaidaDto>()), Times.Never);
    }
}
