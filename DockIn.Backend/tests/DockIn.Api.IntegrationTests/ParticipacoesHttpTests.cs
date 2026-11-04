using System.Net;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

[Trait("Issue", "I038"), Trait("Area", "LIC")]
public sealed class ParticipacoesHttpTests(HistoricoLicitacoesApiFactory factory)
    : IClassFixture<HistoricoLicitacoesApiFactory>
{
    [Fact, Trait("TestCase", "TC-IT-LIC-3801")]
    public async Task Participacoes_ComLicitador_DevolveApenasEncerradasPropriasSemDadosInternos()
    {
        // Arrange
        using var client = await factory.ClienteAsync("licitador-web");
        // Act
        using var resposta = await client.GetAsync("/minhas-participacoes");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var pagina = json.RootElement;
        pagina.GetProperty("total").GetString().Should().Be("3");
        var itens = pagina.GetProperty("itens").EnumerateArray().ToArray();
        itens.Select(i => i.GetProperty("licitacaoId").GetString()).Should().Equal(
            factory.OutraSelecionadaId.ToString(), factory.SemSelecaoId.ToString(), factory.SelecionadaId.ToString());
        itens.Select(i => i.GetProperty("estado").GetString()).Should().OnlyContain(e => e == "Encerrado");
        itens.Select(i => i.GetProperty("algumaPropostaMinhaSelecionada").GetBoolean())
            .Should().Equal(false, false, true);
        itens.Select(i => i.EnumerateObject().Select(p => p.Name).ToArray()).Should().AllSatisfy(campos =>
            campos.Should().BeEquivalentTo("licitacaoId", "artigoId", "nomeArtigo", "unidade",
                "quantidadePretendida", "prazoSubmissao", "estado", "dataEncerramento",
                "algumaPropostaMinhaSelecionada"));
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3802")]
    public async Task Participacao_ComIdProprio_DevolveResultadoDocumentado()
    {
        // Arrange
        using var client = await factory.ClienteAsync("licitador-web");
        // Act
        using var resposta = await client.GetAsync($"/minhas-participacoes/{factory.SelecionadaId}");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("licitacaoId").GetString().Should().Be(factory.SelecionadaId.ToString());
        json.RootElement.GetProperty("algumaPropostaMinhaSelecionada").GetBoolean().Should().BeTrue();
        json.RootElement.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(
            "licitacaoId", "artigoId", "nomeArtigo", "unidade", "quantidadePretendida",
            "prazoSubmissao", "estado", "dataEncerramento", "algumaPropostaMinhaSelecionada");
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3803")]
    [InlineData("alheia")]
    [InlineData("aberta")]
    [InlineData("inexistente")]
    public async Task Participacao_SemResultadoAcessivel_Devolve404(string cenario)
    {
        // Arrange
        using var client = await factory.ClienteAsync("licitador-web");
        var ids = new Dictionary<string, long>
        {
            ["alheia"] = factory.AlheiaId, ["aberta"] = factory.AbertaId, ["inexistente"] = long.MaxValue
        };
        // Act
        using var resposta = await client.GetAsync($"/minhas-participacoes/{ids[cenario]}");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("NAO_ENCONTRADO");
    }
}
