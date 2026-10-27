using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Api.IntegrationTests;

[Trait("Area", "API")]
[Trait("Issue", "I033")]
public sealed class AjustesInventarioPostgreSqlTests(AjustesInventarioApiFactory factory)
    : IClassFixture<AjustesInventarioApiFactory>, IAsyncLifetime
{
    private AjustesInventarioApiFactory.DadosAjuste _dados = null!;

    public async Task InitializeAsync() => _dados = await factory.PrepararAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private object Pedido(string quantidade = "8.125", string versao = "1", string? justificacao = " Contagem física ") => new
    {
        localizacaoId = _dados.LocalId.ToString(CultureInfo.InvariantCulture),
        loteId = _dados.LoteId.ToString(CultureInfo.InvariantCulture),
        quantidade,
        justificacao,
        versaoObservada = versao
    };

    private async Task VerificarSaldoAsync(decimal quantidade, long versao, int movimentos)
    {
        await using var context = factory.CreateContext();
        var stock = await context.StocksLocalizacao.SingleAsync();
        stock.Quantidade.Should().Be(quantidade);
        stock.Versao.Should().Be(versao);
        (await context.Set<OperacaoStock>().CountAsync()).Should().Be(movimentos);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3310")]
    [InlineData("0")]
    [InlineData("0.001")]
    [InlineData("8.125")]
    [InlineData("12.5")]
    [InlineData("999999999999999.999")]
    public async Task Registar_ContagemValida_GravaPostgreSqlEDevolveComprovativo(string quantidade)
    {
        // Arrange
        using var client = await factory.ClienteAsync();

        // Act
        using var response = await client.PostAsJsonAsync("/movimentos/ajustes", Pedido(quantidade));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = json.RootElement;
        response.Headers.Location!.ToString().Should().EndWith("/movimentos/" + item.GetProperty("id").GetString());
        item.GetProperty("quantidadeResultante").GetString().Should().Be(quantidade);
        item.GetProperty("justificacao").GetString().Should().Be("Contagem física");
        item.GetProperty("data").GetString().Should().Be("2026-10-26T12:00:00.0000000Z");
        await VerificarSaldoAsync(decimal.Parse(quantidade, CultureInfo.InvariantCulture), 2, 1);
        await using var context = factory.CreateContext();
        var movimento = await context.Set<OperacaoStock>().SingleAsync();
        movimento.StockLocalizacaoId.Should().Be(_dados.StockId);
        movimento.UtilizadorId.Should().Be(_dados.OperadorId);
        movimento.Tipo.Should().Be(TipoOperacaoStock.Ajuste);
        movimento.Data.Should().Be(AjustesInventarioApiFactory.Agora);
        movimento.Justificacao.Should().Be("Contagem física");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3311")]
    public async Task Obter_AjusteDoProprioOperador_DevolveComprovativoDoPost()
    {
        // Arrange
        using var client = await factory.ClienteAsync();
        using var criado = await client.PostAsJsonAsync("/movimentos/ajustes", Pedido());
        criado.EnsureSuccessStatusCode();
        var comprovativo = await criado.Content.ReadAsStringAsync();

        // Act
        using var response = await client.GetAsync(criado.Headers.Location);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be(comprovativo);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3312")]
    [InlineData("-0.001", "1", "Contagem", 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("10", "1", "Contagem", 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("0.0001", "1", "Contagem", 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("1000000000000000", "1", "Contagem", 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("8", "1", null, 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("8", "1", "   ", 422, "ENTIDADE_IMPROCESSAVEL")]
    [InlineData("8", "0", "Contagem", 409, "CONFLITO")]
    [InlineData("10", "0", "Contagem", 409, "CONFLITO")]
    public async Task Registar_ContagemInvalidaOuDesatualizada_DevolveProblemaSemGravar(
        string quantidade, string versao, string? justificacao, int status, string codigo)
    {
        // Arrange
        using var client = await factory.ClienteAsync();

        // Act
        using var response = await client.PostAsJsonAsync("/movimentos/ajustes", Pedido(quantidade, versao, justificacao));

        // Assert
        ((int)response.StatusCode).Should().Be(status);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be(codigo);
        json.RootElement.GetProperty("mensagem").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.TryGetProperty("erros", out _).Should().BeTrue();
        await VerificarSaldoAsync(10, 1, 0);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3313")]
    public async Task Registar_LocalizacaoSemExistencia_Devolve404SemCriarStock()
    {
        // Arrange
        using var client = await factory.ClienteAsync();
        var pedido = new
        {
            localizacaoId = _dados.LocalVazioId.ToString(CultureInfo.InvariantCulture),
            loteId = _dados.LoteId.ToString(CultureInfo.InvariantCulture),
            quantidade = "8",
            justificacao = "Contagem",
            versaoObservada = "0"
        };

        // Act
        using var response = await client.PostAsJsonAsync("/movimentos/ajustes", pedido);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await VerificarSaldoAsync(10, 1, 0);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3314")]
    [InlineData("Mobile")]
    [InlineData("Web")]
    public async Task Registar_GestorSemPermissao_Devolve403SemGravar(string plataforma)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor", plataforma);

        // Act
        using var response = await client.PostAsJsonAsync("/movimentos/ajustes", Pedido());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await VerificarSaldoAsync(10, 1, 0);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3315")]
    public async Task Registar_SemSessao_Devolve401SemGravar()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.PostAsJsonAsync("/movimentos/ajustes", Pedido());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await VerificarSaldoAsync(10, 1, 0);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3316")]
    public async Task Obter_AjusteDeOutroOperador_Devolve404()
    {
        // Arrange
        using var autor = await factory.ClienteAsync();
        using var criado = await autor.PostAsJsonAsync("/movimentos/ajustes", Pedido());
        criado.EnsureSuccessStatusCode();
        using var outro = await factory.ClienteAsync("outro");

        // Act
        using var response = await outro.GetAsync(criado.Headers.Location);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await VerificarSaldoAsync(8.125m, 2, 1);
    }
}
