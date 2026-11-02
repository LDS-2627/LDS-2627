using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using DockIn.Domain.Models;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Api.IntegrationTests;

[Trait("Issue", "I030")]
[Trait("Area", "API")]
public sealed class PesquisaInventarioHttpTests(InventarioApiFactory factory) : IClassFixture<InventarioApiFactory>
{
    [Theory]
    [Trait("TestCase", "TC-IT-API-3001")]
    [InlineData("gestor-web", "artigos")]
    [InlineData("operador-mobile", "artigos")]
    [InlineData("gestor-web", "existencias")]
    [InlineData("operador-mobile", "existencias")]
    public async Task Consultar_PerfilEPlataformaAutorizados_DevolvePagina(string conta, string recurso)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var response = await client.GetAsync("/inventario/" + recurso);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        var texto = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(texto);
        json.RootElement.GetProperty("itens").ValueKind.Should().Be(JsonValueKind.Array);
        json.RootElement.GetProperty("total").ValueKind.Should().Be(JsonValueKind.String);
        json.RootElement.GetProperty("numeroPagina").GetInt32().Should().Be(1);
        json.RootElement.GetProperty("tamanhoPagina").GetInt32().Should().Be(30);
        texto.Should().NotContain("password").And.NotContain("PasswordHash");
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3002")]
    [InlineData("/inventario/artigos?pesquisa=%20cAIxAs%20", 2)]
    [InlineData("/inventario/artigos?ativo=false", 1)]
    [InlineData("/inventario/artigos?pesquisa=Sem%20stock", 1)]
    [InlineData("/inventario/existencias?armazemId=10&localizacaoId=102&artigoId=100&loteId=200", 1)]
    [InlineData("/inventario/existencias?pesquisa=far-2026", 1)]
    [InlineData("/inventario/existencias?localizacaoId=103", 0)]
    [InlineData("/inventario/existencias?armazemId=9999", 0)]
    [InlineData("/inventario/artigos?pesquisa=inexistente", 0)]
    public async Task Consultar_FiltrosDePesquisa_DevolveCorrespondenciasPersistidas(string url, int total)
    {
        // Arrange
        using var client = await factory.ClienteAsync("operador-mobile");

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be(total.ToString());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(total);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3003")]
    public async Task ConsultarExistenciasAsync_ValoresPersistidos_PreservaPrecisaoEstadoEVersao()
    {
        // Arrange
        using var client = await factory.ClienteAsync("operador-mobile");

        // Act
        using var response = await client.GetAsync("/inventario/existencias");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var itens = json.RootElement.GetProperty("itens");
        itens[0].GetProperty("stockLocalizacaoId").GetString().Should().Be("1");
        itens[0].GetProperty("armazemId").GetString().Should().Be("10");
        itens[0].GetProperty("localizacaoId").GetString().Should().Be("101");
        itens[0].GetProperty("artigoId").GetString().Should().Be("100");
        itens[0].GetProperty("loteId").GetString().Should().Be("200");
        itens[0].GetProperty("versao").GetString().Should().Be("9007199254740993");
        itens[1].GetProperty("quantidade").GetString().Should().Be("0");
        itens[1].GetProperty("localizacaoAtiva").GetBoolean().Should().BeFalse();
        itens[3].GetProperty("unidade").GetString().Should().Be("Quilograma");
        itens[3].GetProperty("quantidade").GetString().Should().Be("1.25");
        itens[3].GetProperty("validade").GetString().Should().Be("2026-01-01");
        itens[4].GetProperty("quantidade").GetString().Should().Be("999999999999999.999");
        itens[4].GetProperty("versao").GetString().Should().Be("9223372036854775807");
        itens[5].GetProperty("quantidade").GetString().Should().Be("0.001");
        itens[5].GetProperty("validade").ValueKind.Should().Be(JsonValueKind.Null);
        await using var context = factory.CreateContext();
        (await context.StocksLocalizacao.CountAsync()).Should().Be(6);
        (await context.Set<OperacaoStock>().CountAsync()).Should().Be(0);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3004")]
    [InlineData("/inventario/existencias?numeroPagina=2&tamanhoPagina=2", 2, "6")]
    [InlineData("/inventario/existencias?numeroPagina=4&tamanhoPagina=2", 0, "6")]
    [InlineData("/inventario/artigos?numeroPagina=2&tamanhoPagina=2", 2, "5")]
    [InlineData("/inventario/artigos?numeroPagina=4&tamanhoPagina=2", 0, "5")]
    [InlineData("/inventario/existencias?tamanhoPagina=1", 1, "6")]
    [InlineData("/inventario/existencias?tamanhoPagina=100", 6, "6")]
    public async Task Consultar_PaginacaoValida_MantemTotalAntesDaPagina(string url, int quantidade, string total)
    {
        // Arrange
        using var client = await factory.ClienteAsync("gestor-web");

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(quantidade);
        json.RootElement.GetProperty("total").GetString().Should().Be(total);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3005")]
    [InlineData("/inventario/existencias?armazemId=0")]
    [InlineData("/inventario/existencias?localizacaoId=-1")]
    [InlineData("/inventario/existencias?artigoId=abc")]
    [InlineData("/inventario/existencias?loteId=9223372036854775808")]
    [InlineData("/inventario/existencias?loteId=")]
    [InlineData("/inventario/existencias?loteId=%20")]
    [InlineData("/inventario/existencias?numeroPagina=0")]
    [InlineData("/inventario/existencias?tamanhoPagina=101")]
    [InlineData("/inventario/existencias?numeroPagina=2147483647&tamanhoPagina=100")]
    [InlineData("/inventario/artigos?numeroPagina=-1")]
    [InlineData("/inventario/artigos?tamanhoPagina=0")]
    [InlineData("/inventario/artigos?ativo=abc")]
    public async Task Consultar_FiltrosInvalidos_DevolveProblema400(string url)
    {
        // Arrange
        using var client = await factory.ClienteAsync("operador-mobile");

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("PEDIDO_INVALIDO");
        json.RootElement.GetProperty("mensagem").GetString().Should().NotBeNullOrWhiteSpace();
        json.RootElement.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3006")]
    [InlineData("gestor-mobile", "artigos")]
    [InlineData("gestor-mobile", "existencias")]
    [InlineData("administrador-web", "artigos")]
    [InlineData("administrador-web", "existencias")]
    [InlineData("licitador-web", "artigos")]
    [InlineData("licitador-web", "existencias")]
    public async Task Consultar_PerfilSemPermissao_Devolve403(string conta, string recurso)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var response = await client.GetAsync("/inventario/" + recurso + "?numeroPagina=0");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("codigo").GetString().Should().Be("ACESSO_NEGADO");
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3007")]
    [InlineData("artigos")]
    [InlineData("existencias")]
    public async Task Consultar_SemSessao_Devolve401(string recurso)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/inventario/" + recurso);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.Should().ContainSingle(h => h.Scheme == "Bearer");
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3008")]
    [InlineData("artigos")]
    [InlineData("existencias")]
    public async Task Consultar_SessaoRevogada_Devolve401(string recurso)
    {
        // Arrange
        using var client = await factory.ClienteAsync("operador-mobile");
        using var logout = await client.DeleteAsync("/auth/sessao");
        logout.EnsureSuccessStatusCode();

        // Act
        using var response = await client.GetAsync("/inventario/" + recurso);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3009")]
    public async Task Consultar_TokenInvalido_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalido");

        // Act
        using var response = await client.GetAsync("/inventario/existencias");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3010")]
    [InlineData("operador-mobile")]
    [InlineData("gestor-web")]
    public async Task ListarCatalogo_PerfilDeInventario_NaoObtemPermissoesDeAdministrador(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var response = await client.GetAsync("/catalogo/artigos");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3011")]
    public async Task Alocar_OperadorMobile_NaoAdquirePermissaoPelaPesquisa()
    {
        // Arrange
        using var client = await factory.ClienteAsync("operador-mobile");

        // Act
        using var response = await client.PostAsync("/inventario/alocacoes", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3012")]
    public async Task ListarCatalogo_AdministradorWeb_MantemConsultaDoCatalogo()
    {
        // Arrange
        using var client = await factory.ClienteAsync("administrador-web");

        // Act
        using var response = await client.GetAsync("/catalogo/artigos");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("total").GetString().Should().Be("5");
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3013")]
    public async Task ListarCatalogo_SemSessao_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/catalogo/artigos");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
    [Theory]
    [Trait("TestCase", "TC-IT-API-3014")]
    [InlineData("gestor-web")]
    [InlineData("operador-mobile")]
    public async Task ConsultarStock_AliasDocumentado_DevolveMesmaPaginaEFiltragem(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);
        const string filtros = "?artigoId=100&numeroPagina=1&tamanhoPagina=1";

        // Act
        using var stock = await client.GetAsync("/inventario/stock" + filtros);
        using var existencias = await client.GetAsync("/inventario/existencias" + filtros);

        // Assert
        stock.StatusCode.Should().Be(HttpStatusCode.OK);
        existencias.StatusCode.Should().Be(HttpStatusCode.OK);
        (await stock.Content.ReadAsStringAsync()).Should().Be(await existencias.Content.ReadAsStringAsync());
    }

    [Theory]
    [Trait("TestCase", "TC-IT-API-3015")]
    [InlineData("gestor-mobile")]
    [InlineData("administrador-web")]
    [InlineData("licitador-web")]
    public async Task ConsultarStock_PerfilSemPermissao_Devolve403(string conta)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var response = await client.GetAsync("/inventario/stock");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-API-3016")]
    public async Task ConsultarStock_SemSessao_Devolve401()
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync("/inventario/stock");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
