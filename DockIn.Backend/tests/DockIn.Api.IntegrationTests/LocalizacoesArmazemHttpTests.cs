using System.Net;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

// GET /armazens/{armazemId}/localizacoes sobre PostgreSQL real.
// Dados (DadosPesquisaInventario.sql): armazém 10 ativo com 101 (ativa), 102 (inativa) e 103 (ativa);
// armazém 20 inativo com 201 (ativa).
[Trait("Issue", "I095"), Trait("Area", "API")]
public sealed class LocalizacoesArmazemHttpTests(InventarioApiFactory factory)
    : IClassFixture<InventarioApiFactory>
{
    [Theory, Trait("TestCase", "TC-IT-API-9501")]
    [InlineData("gestor-web", "", "101,102,103")]
    [InlineData("gestor-web", "?ativa=true", "101,103")]
    [InlineData("gestor-web", "?ativa=false", "102")]
    [InlineData("administrador-web", "", "101,102,103")]
    public async Task ListarPorArmazem_ComPerfilAutorizado_DevolveSoAsLocalizacoesDoArmazem(
        string conta, string query, string idsEsperados)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var resposta = await client.GetAsync("/armazens/10/localizacoes" + query);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var itens = json.RootElement.GetProperty("itens").EnumerateArray().ToArray();
        itens.Select(i => i.GetProperty("localizacaoId").GetString()).Should().Equal(idsEsperados.Split(','));
        itens.Select(i => i.GetProperty("armazemId").GetString()).Should().OnlyContain(a => a == "10");
        json.RootElement.GetProperty("total").GetString().Should().Be(itens.Length.ToString());
    }

    [Fact, Trait("TestCase", "TC-IT-API-9502")]
    public async Task ListarPorArmazem_ComArmazemInativo_ContinuaConsultavel()
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync("/armazens/20/localizacoes");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("localizacaoId").GetString())
            .Should().Equal("201");
    }

    [Fact, Trait("TestCase", "TC-IT-API-9503")]
    public async Task ListarPorArmazem_ComArmazemInexistente_Devolve404()
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync("/armazens/999999/localizacoes");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("NAO_ENCONTRADO");
    }

    [Fact, Trait("TestCase", "TC-IT-API-9504")]
    public async Task ListarPorArmazem_SemSessao_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var resposta = await client.GetAsync("/armazens/10/localizacoes");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory, Trait("TestCase", "TC-IT-API-9505")]
    [InlineData("licitador-web")]
    [InlineData("operador-mobile")]
    [InlineData("gestor-mobile")]
    public async Task ListarPorArmazem_ComPerfilOuPlataformaSemPermissao_Devolve403(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var resposta = await client.GetAsync("/armazens/10/localizacoes");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Limite: a página 1 de tamanho 3 traz as três; a página 2 já está vazia mas mantém o total.
    [Theory, Trait("TestCase", "TC-IT-API-9506")]
    [InlineData(1, 3, 3)]
    [InlineData(2, 3, 0)]
    [InlineData(2, 2, 1)]
    public async Task ListarPorArmazem_ComPaginacaoNoLimite_DevolvePaginaComTotal(
        int numeroPagina, int tamanhoPagina, int itensEsperados)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync(
            $"/armazens/10/localizacoes?numeroPagina={numeroPagina}&tamanhoPagina={tamanhoPagina}");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(itensEsperados);
        json.RootElement.GetProperty("total").GetString().Should().Be("3");
    }

    [Theory, Trait("TestCase", "TC-IT-API-9507")]
    [InlineData("numeroPagina=0")]
    [InlineData("tamanhoPagina=0")]
    [InlineData("tamanhoPagina=101")]
    public async Task ListarPorArmazem_ComPaginacaoInvalida_Devolve400(string query)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var resposta = await client.GetAsync("/armazens/10/localizacoes?" + query);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
