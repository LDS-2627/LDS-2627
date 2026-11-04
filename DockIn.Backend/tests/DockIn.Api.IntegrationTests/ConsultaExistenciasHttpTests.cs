using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

public sealed class ConsultaExistenciasHttpTests(DockInApiFactory factory) : IClassFixture<DockInApiFactory>
{
    private async Task<HttpClient> Cliente(string? token = null)
    {
        var client = factory.CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await factory.CriarTokenAsync(token));
        }

        return client;
    }

    [Trait("TestCase", "TC-IT-API-47008")]
    [Theory]
    [InlineData("gestor-web", "stock")]
    [InlineData("gestor-mobile", "stock")]
    [InlineData("gestor-web", "adjacentes/stock")]
    [InlineData("gestor-mobile", "adjacentes/stock")]
    public async Task ConsultarStock_ComGestorNasDuasPlataformas_Devolve200(string token, string rota)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Trait("TestCase", "TC-IT-API-47007")]
    [Theory]
    [InlineData(null, "stock")]
    [InlineData(null, "adjacentes/stock")]
    [InlineData("expirado", "stock")]
    [InlineData("revogado", "adjacentes/stock")]
    public async Task Consultar_SemSessaoValida_Devolve401(string? token, string rota)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        (json.RootElement.GetProperty("codigo")
            .GetString()).Should().Be("NAO_AUTENTICADO");
    }

    [Trait("TestCase", "TC-IT-API-47006")]
    [Theory]
    [InlineData("operador-mobile", "stock", 403)]
    [InlineData("operador-mobile", "adjacentes/stock", 403)]
    [InlineData("administrador-web", "stock", 403)]
    [InlineData("administrador-web", "adjacentes/stock", 403)]
    [InlineData("licitador-web", "stock", 403)]
    [InlineData("licitador-web", "adjacentes/stock", 403)]
    [InlineData("gestor-outra-plataforma", "stock", 401)]
    [InlineData("gestor-outra-plataforma", "adjacentes/stock", 401)]
    public async Task ConsultarStock_ComPerfilOuPlataformaNaoPermitidos_RecusaAcesso(string token, string rota, int status)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        ((int)response.StatusCode).Should().Be(status);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        (json.RootElement.GetProperty("codigo")
            .GetString()).Should().Be(status == 401 ? "NAO_AUTENTICADO" : "ACESSO_NEGADO");
    }

    [Trait("TestCase", "TC-IT-API-47005")]
    [Fact]
    public async Task ConsultarStock_ComIdsEQuantidades_PreservaPrecisaoEmStrings()
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync("/localizacoes/101/stock");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var local = json.RootElement;
        (local.GetProperty("localizacaoId")
            .GetString()).Should().Be("101");
        (local.GetProperty("armazemId")
            .GetString()).Should().Be("10");
        var linhas = local.GetProperty("existencias");
        var primeira = linhas[0];
        (primeira.GetProperty("stockLocalizacaoId")
            .GetString()).Should().Be("9007199254740993");
        (primeira.GetProperty("versao")
            .GetString()).Should().Be("9007199254740993");
        (primeira.GetProperty("artigoId")
            .GetString()).Should().Be("100");
        (primeira.GetProperty("loteId")
            .GetString()).Should().Be("200");
        (primeira.GetProperty("quantidade")
            .GetString()).Should().Be("3");
        (linhas[1]
            .GetProperty("quantidade")
            .GetString()).Should().Be("1.250");
    }

    [Trait("TestCase", "TC-IT-API-47004")]
    [Fact]
    public async Task ConsultarStock_ComQuantidadeZero_TemRegistosSemStock()
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync("/localizacoes/102/stock");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        (json.RootElement.GetProperty("temStock")
            .GetBoolean()).Should().Be(false);
        (json.RootElement.GetProperty("temRegistos")
            .GetBoolean()).Should().Be(true);
        (json.RootElement.GetProperty("ativa")
            .GetBoolean()).Should().BeFalse();
        (json.RootElement.GetProperty("existencias")[0]
            .GetProperty("quantidade")
            .GetString()).Should().Be("0");
    }

    [Trait("TestCase", "TC-IT-API-47003")]
    [Fact]
    public async Task ConsultarStock_SemExistencias_NaoTemRegistosNemStock()
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync("/localizacoes/104/stock");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        (json.RootElement.GetProperty("temStock")
            .GetBoolean()).Should().Be(false);
        (json.RootElement.GetProperty("temRegistos")
            .GetBoolean()).Should().Be(false);
    }

    [Trait("TestCase", "TC-IT-API-47002")]
    [Fact]
    public async Task ConsultarAdjacentes_ComLigacoesEmCadeia_NaoIncluiSegundoSalto()
    {
        using var client = await Cliente("gestor-mobile");
        using var response = await client.GetAsync("/localizacoes/101/adjacentes/stock");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        (json.RootElement.GetProperty("localizacaoOrigemId")
            .GetString()).Should().Be("101");
        var locais = json.RootElement.GetProperty("adjacentes");
        locais.GetArrayLength().Should().Be(1);
        (locais[0]
            .GetProperty("localizacaoId")
            .GetString()).Should().Be("102");
    }

    [Trait("TestCase", "TC-IT-API-47001")]
    [Theory]
    [InlineData(0, 400, "PEDIDO_INVALIDO")]
    [InlineData(-1, 400, "PEDIDO_INVALIDO")]
    [InlineData(999999, 404, "NAO_ENCONTRADO")]
    public async Task ConsultarStock_ComIdentificadorInvalidoOuInexistente_DevolveProblema(long id, int status, string codigo)
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync($"/localizacoes/{id}/stock");

        ((int)response.StatusCode).Should().Be(status);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        (json.RootElement.GetProperty("codigo")
            .GetString()).Should().Be(codigo);
        (string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId")
            .GetString())).Should().BeFalse();
    }
}
