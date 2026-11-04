using System.Net;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

[Trait("Issue", "I038"), Trait("Area", "LIC")]
public sealed class ParticipacoesHttpTests(HistoricoLicitacoesApiFactory factory)
    : IClassFixture<HistoricoLicitacoesApiFactory>
{
    [Theory, Trait("TestCase", "TC-IT-LIC-3804")]
    [InlineData("/minhas-participacoes")]
    [InlineData("/minhas-participacoes/1")]
    public async Task Participacoes_SemSessao_Devolve401(string rota)
    {
        // Arrange
        using var client = factory.CreateClient();
        // Act
        using var resposta = await client.GetAsync(rota);
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3805")]
    [InlineData("gestor-web", "/minhas-participacoes")]
    [InlineData("administrador-web", "/minhas-participacoes")]
    [InlineData("operador-mobile", "/minhas-participacoes")]
    [InlineData("gestor-mobile", "/minhas-participacoes")]
    [InlineData("gestor-web", "/minhas-participacoes/1")]
    public async Task Participacoes_ComPerfilOuPlataformaSemPermissao_Devolve403(string conta, string rota)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);
        // Act
        using var resposta = await client.GetAsync(rota);
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3806")]
    [InlineData("numeroPagina=0")]
    [InlineData("numeroPagina=-1")]
    [InlineData("tamanhoPagina=0")]
    [InlineData("tamanhoPagina=-1")]
    [InlineData("tamanhoPagina=101")]
    [InlineData("numeroPagina=2147483647&tamanhoPagina=100")]
    public async Task Participacoes_ComPaginacaoInvalida_Devolve400(string query)
    {
        // Arrange
        using var client = await factory.ClienteAsync("licitador-web");
        // Act
        using var resposta = await client.GetAsync("/minhas-participacoes?" + query);
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory, Trait("TestCase", "TC-IT-LIC-3807")]
    [InlineData(1, 1, 1)]
    [InlineData(2, 1, 1)]
    [InlineData(4, 1, 0)]
    [InlineData(1, 100, 3)]
    public async Task Participacoes_ComPaginacaoValida_PreservaTotalEOrdem(int numero, int tamanho, int quantidade)
    {
        // Arrange
        using var client = await factory.ClienteAsync("licitador-web");
        var esperados = new[] { factory.OutraSelecionadaId, factory.SemSelecaoId, factory.SelecionadaId }
            .Skip((numero - 1) * tamanho).Take(tamanho).Select(id => id.ToString()).ToArray();
        // Act
        using var resposta = await client.GetAsync($"/minhas-participacoes?numeroPagina={numero}&tamanhoPagina={tamanho}");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("3");
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(numero);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(tamanho);
        var itens = json.RootElement.GetProperty("itens").EnumerateArray().ToArray();
        itens.Should().HaveCount(quantidade);
        itens.Select(i => i.GetProperty("licitacaoId").GetString()).Should().Equal(esperados);
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3808")]
    public async Task Participacoes_ComContaSemParticipacoes_DevolvePaginaVazia()
    {
        // Arrange
        using var client = await factory.ClienteAsync("sem-participacoes-web");
        // Act
        using var resposta = await client.GetAsync("/minhas-participacoes");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("0");
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(0);
    }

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

    [Fact, Trait("TestCase", "TC-IT-LIC-3809")]
    public async Task Participacoes_ComLicitadorEGestor_ExpoeJustificacaoApenasAoGestor()
    {
        // Arrange
        using var licitador = await factory.ClienteAsync("licitador-web");
        using var gestor = await factory.ClienteAsync("outro-gestor-web");
        // Act
        using var respostaLicitador = await licitador.GetAsync("/minhas-participacoes");
        using var respostaGestor = await gestor.GetAsync($"/licitacoes/{factory.SelecionadaId}");
        // Assert
        respostaLicitador.StatusCode.Should().Be(HttpStatusCode.OK);
        respostaGestor.StatusCode.Should().Be(HttpStatusCode.OK);
        using var jsonLicitador = JsonDocument.Parse(await respostaLicitador.Content.ReadAsStringAsync());
        using var jsonGestor = JsonDocument.Parse(await respostaGestor.Content.ReadAsStringAsync());
        var itens = jsonLicitador.RootElement.GetProperty("itens").EnumerateArray().ToArray();
        itens.SelectMany(i => i.EnumerateObject().Select(p => p.Name))
            .Should().NotContain("justificacaoEncerramento");
        var participacao = itens.Single(i => i.GetProperty("licitacaoId").GetString() == factory.SelecionadaId.ToString());
        participacao.GetProperty("estado").GetString().Should().Be("Encerrado");
        participacao.GetProperty("dataEncerramento").GetString()
            .Should().Be(jsonGestor.RootElement.GetProperty("dataEncerramento").GetString());
        participacao.GetProperty("algumaPropostaMinhaSelecionada").GetBoolean().Should().BeTrue();
        jsonGestor.RootElement.GetProperty("justificacaoEncerramento").GetString()
            .Should().Be("Justificação interna reservada");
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
            ["alheia"] = factory.AlheiaId,
            ["aberta"] = factory.AbertaId,
            ["inexistente"] = long.MaxValue
        };
        // Act
        using var resposta = await client.GetAsync($"/minhas-participacoes/{ids[cenario]}");
        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("NAO_ENCONTRADO");
    }
}
