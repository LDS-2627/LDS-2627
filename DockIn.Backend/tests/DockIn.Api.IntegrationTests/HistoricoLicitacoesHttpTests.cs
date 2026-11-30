using System.Net;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

[Trait("Issue", "I038"), Trait("Area", "LIC")]
public sealed class HistoricoLicitacoesHttpTests(HistoricoLicitacoesApiFactory factory)
    : IClassFixture<HistoricoLicitacoesApiFactory>
{
    [Theory, Trait("TestCase", "TC-IT-LIC-3810")]
    [InlineData("gestor-web")]
    [InlineData("outro-gestor-web")]
    public async Task Historico_ComGestorCriadorOuOutro_DevolveTodasAsEncerradas(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);
        // Act
        using var resposta = await client.GetAsync("/licitacoes/historico");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("4");
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(1);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(30);
        var itens = json.RootElement.GetProperty("itens").EnumerateArray().ToArray();
        itens.Select(i => i.GetProperty("id").GetString()).Should().Equal(factory.AlheiaId.ToString(),
            factory.OutraSelecionadaId.ToString(), factory.SemSelecaoId.ToString(), factory.SelecionadaId.ToString());
        itens.Select(i => i.GetProperty("estado").GetString()).Should().OnlyContain(e => e == "Encerrado");
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3811")]
    public async Task Historico_SemSessao_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();
        // Act
        using var resposta = await client.GetAsync("/licitacoes/historico");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3812")]
    [InlineData("licitador-web")]
    [InlineData("administrador-web")]
    [InlineData("operador-mobile")]
    [InlineData("gestor-mobile")]
    public async Task Historico_ComPerfilOuPlataformaSemPermissao_Devolve403(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);
        // Act
        using var resposta = await client.GetAsync("/licitacoes/historico");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3813")]
    [InlineData("pagina=0")]
    [InlineData("pagina=-1")]
    [InlineData("tamanho=0")]
    [InlineData("tamanho=-1")]
    [InlineData("tamanho=101")]
    public async Task Historico_ComPaginacaoInvalida_Devolve422(string query)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");
        // Act
        using var resposta = await client.GetAsync("/licitacoes/historico?" + query);
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // I095 — critério 6: (int.MaxValue − 1) × 100 dava a volta no int e acabava em 500.
    [Theory, Trait("TestCase", "TC-IT-LIC-9508"), Trait("Issue", "I095")]
    [InlineData(5, 1)]
    [InlineData(2147483647, 1)]
    [InlineData(2147483647, 100)]
    public async Task Historico_ComPaginaParaLaDoTotalOuExtrema_DevolvePaginaVaziaComTotal(int numero, int tamanho)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync($"/licitacoes/historico?pagina={numero}&tamanho={tamanho}");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(0);
        json.RootElement.GetProperty("total").GetString().Should().Be("4");
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3814")]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(5, 1)]
    [InlineData(1, 100)]
    public async Task Historico_ComPaginacaoValida_PreservaTotalEOrdem(int numero, int tamanho)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");
        var esperados = new[] { factory.AlheiaId, factory.OutraSelecionadaId, factory.SemSelecaoId, factory.SelecionadaId }
            .Skip((numero - 1) * tamanho).Take(tamanho).Select(id => id.ToString()).ToArray();
        // Act
        using var resposta = await client.GetAsync($"/licitacoes/historico?pagina={numero}&tamanho={tamanho}");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("4");
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(numero);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(tamanho);
        json.RootElement.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("id").GetString())
            .Should().Equal(esperados);
    }
}
