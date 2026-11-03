using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using Moq;
using FluentAssertions;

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

    [Trait("TestCase", "TC-IT-API-47032")]
    [Fact]
    public async Task RegistarSaida_ComPedidoEmStrings_DevolveMovimentoComIdsEQuantidadeEmString()
    {
        factory.SaidaStockMock.Setup(s => s.RegistarSaidaAsync(new RegistarSaidaDto(2.5m, 5, 10)))
            .ReturnsAsync(new MovimentoStockDto(9007199254740993, 77, 3, TipoOperacaoStock.Saida, 10m, null,
                new DateTimeOffset(2026, 10, 24, 11, 0, 0, TimeSpan.FromHours(1))));
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas",
            Json("""{"localizacaoId":"10","loteId":"5","quantidade":"2.500"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/movimentos/9007199254740993");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var movimento = json.RootElement;
        movimento.GetProperty("operacaoStockId").GetString().Should().Be("9007199254740993");
        movimento.GetProperty("stockLocalizacaoId").GetString().Should().Be("77");
        movimento.GetProperty("utilizadorId").GetString().Should().Be("3");
        movimento.GetProperty("tipo").GetString().Should().Be("Saida");
        movimento.GetProperty("quantidadeResultante").GetString().Should().Be("10");
        movimento.GetProperty("data").GetString().Should().Be("2026-10-24T10:00:00Z");
    }

    [Trait("TestCase", "TC-IT-API-47031")]
    [Fact]
    public async Task RegistarSaida_ComStockInsuficiente_Devolve409()
    {
        factory.SaidaStockMock.Setup(s => s.RegistarSaidaAsync(new RegistarSaidaDto(101m, 5, 10)))
            .ThrowsAsync(new ConflitoException("A quantidade é superior à disponível nesta localização."));
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas",
            Json("""{"localizacaoId":"10","loteId":"5","quantidade":"101"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("CONFLITO");
    }

    [Trait("TestCase", "TC-IT-API-47030")]
    [Theory]
    [InlineData("""{"localizacaoId":"10","loteId":"5","quantidade":"1,5"}""")]
    [InlineData("""{"localizacaoId":"abc","loteId":"5","quantidade":"1"}""")]
    public async Task RegistarSaida_ComIdsOuQuantidadeDeFormatoInvalido_Devolve400SemRegistar(string corpo)
    {
        factory.SaidaStockMock.Invocations.Clear();
        using var client = await Operador();

        using var response = await client.PostAsync("/movimentos/saidas", Json(corpo));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        factory.SaidaStockMock.Verify(s => s.RegistarSaidaAsync(It.IsAny<RegistarSaidaDto>()), Times.Never);
    }
}
