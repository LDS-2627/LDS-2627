using System.Net;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

// GET /licitacoes/abertas sobre PostgreSQL real.
// Dados (HistoricoLicitacoesApiFactory): 1 licitação aberta (AbertaId) e 4 encerradas.
[Trait("Issue", "I095"), Trait("Area", "LIC")]
public sealed class LicitacoesAbertasGestorHttpTests(HistoricoLicitacoesApiFactory factory)
    : IClassFixture<HistoricoLicitacoesApiFactory>
{
    [Theory, Trait("TestCase", "TC-IT-LIC-9501")]
    [InlineData("gestor-web")]
    [InlineData("outro-gestor-web")]
    public async Task ConsultarAbertas_ComGestorNaWeb_DevolveSoAsAbertasComVistaCompleta(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var resposta = await client.GetAsync("/licitacoes/abertas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("1");
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(1);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(30);
        var item = json.RootElement.GetProperty("itens").EnumerateArray().Should().ContainSingle().Subject;
        item.GetProperty("id").GetString().Should().Be(factory.AbertaId.ToString());
        item.GetProperty("estado").GetString().Should().Be("Aberto");
        item.GetProperty("nomeArtigo").GetString().Should().Be("Artigo I038");
        item.TryGetProperty("criadaPorId", out _).Should().BeTrue("o Gestor recebe a vista completa (LicitacaoDTO)");
        item.TryGetProperty("dataCriacao", out _).Should().BeTrue();
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-9502")]
    public async Task ConsultarAbertas_SemSessao_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var resposta = await client.GetAsync("/licitacoes/abertas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-9503")]
    [InlineData("licitador-web")]
    [InlineData("administrador-web")]
    [InlineData("operador-mobile")]
    [InlineData("gestor-mobile")]
    public async Task ConsultarAbertas_ComPerfilOuPlataformaSemPermissao_Devolve403(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var resposta = await client.GetAsync("/licitacoes/abertas");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Limite: a única aberta cabe na página 1 de tamanho 1; a página 2 já está vazia mas mantém o total.
    [Theory, Trait("TestCase", "TC-IT-LIC-9504")]
    [InlineData(1, 1, 1)]
    [InlineData(2, 1, 0)]
    [InlineData(1, 100, 1)]
    public async Task ConsultarAbertas_ComPaginacaoNoLimite_DevolvePaginaComTotal(
        int numeroPagina, int tamanhoPagina, int itensEsperados)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync(
            $"/licitacoes/abertas?numeroPagina={numeroPagina}&tamanhoPagina={tamanhoPagina}");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(itensEsperados);
        json.RootElement.GetProperty("total").GetString().Should().Be("1");
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-9505")]
    [InlineData("numeroPagina=0")]
    [InlineData("numeroPagina=-1")]
    [InlineData("tamanhoPagina=0")]
    [InlineData("tamanhoPagina=101")]
    public async Task ConsultarAbertas_ComPaginacaoInvalida_Devolve422(string query)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync("/licitacoes/abertas?" + query);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    // Critério 10: a rota nova não interfere com GET /licitacoes/{id}.
    [Fact, Trait("TestCase", "TC-IT-LIC-9506")]
    public async Task ObterPorId_DepoisDaRotaAbertas_ContinuaADevolverODetalhe()
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync($"/licitacoes/{factory.AbertaId}");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("id").GetString().Should().Be(factory.AbertaId.ToString());
    }
}
