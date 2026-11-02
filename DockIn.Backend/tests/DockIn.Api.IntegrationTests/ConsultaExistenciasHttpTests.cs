using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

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

    [Theory]
    [InlineData("gestor-web", "stock")]
    [InlineData("gestor-mobile", "stock")]
    [InlineData("gestor-web", "adjacentes/stock")]
    [InlineData("gestor-mobile", "adjacentes/stock")]
    public async Task GestorPodeConsultarNasDuasPlataformas(string token, string rota)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null, "stock")]
    [InlineData(null, "adjacentes/stock")]
    [InlineData("expirado", "stock")]
    [InlineData("revogado", "adjacentes/stock")]
    public async Task SemSessaoValidaDevolve401(string? token, string rota)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("NAO_AUTENTICADO", json.RootElement.GetProperty("codigo")
            .GetString());
    }

    [Theory]
    [InlineData("operador-mobile", "stock", 403)]
    [InlineData("operador-mobile", "adjacentes/stock", 403)]
    [InlineData("administrador-web", "stock", 403)]
    [InlineData("administrador-web", "adjacentes/stock", 403)]
    [InlineData("licitador-web", "stock", 403)]
    [InlineData("licitador-web", "adjacentes/stock", 403)]
    [InlineData("gestor-outra-plataforma", "stock", 401)]
    [InlineData("gestor-outra-plataforma", "adjacentes/stock", 401)]
    public async Task PerfilOuPlataformaNaoPermitidosSaoRecusados(string token, string rota, int status)
    {
        using var client = await Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        Assert.Equal(status, (int)response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(status == 401 ? "NAO_AUTENTICADO" : "ACESSO_NEGADO", json.RootElement.GetProperty("codigo")
            .GetString());
    }

    [Fact]
    public async Task ContratoUsaStringsSemPerderPrecisao()
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync("/localizacoes/101/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var local = json.RootElement;
        Assert.Equal("101", local.GetProperty("localizacaoId")
            .GetString());
        Assert.Equal("10", local.GetProperty("armazemId")
            .GetString());
        var linhas = local.GetProperty("existencias");
        var primeira = linhas[0];
        Assert.Equal("9007199254740993", primeira.GetProperty("stockLocalizacaoId")
            .GetString());
        Assert.Equal("9007199254740993", primeira.GetProperty("versao")
            .GetString());
        Assert.Equal("100", primeira.GetProperty("artigoId")
            .GetString());
        Assert.Equal("200", primeira.GetProperty("loteId")
            .GetString());
        Assert.Equal("3", primeira.GetProperty("quantidade")
            .GetString());
        Assert.Equal("1.250", linhas[1]
            .GetProperty("quantidade")
            .GetString());
    }

    [Theory]
    [InlineData(102, false, true)]
    [InlineData(104, false, false)]
    public async Task ZeroEVazioSaoDistintos(long id, bool stock, bool registos)
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync($"/localizacoes/{id}/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(stock, json.RootElement.GetProperty("temStock")
            .GetBoolean());
        Assert.Equal(registos, json.RootElement.GetProperty("temRegistos")
            .GetBoolean());
        if (id == 102)
        {
            Assert.False(json.RootElement.GetProperty("ativa")
                .GetBoolean());
            Assert.Equal("0", json.RootElement.GetProperty("existencias")[0]
                .GetProperty("quantidade")
                .GetString());
        }
    }

    [Fact]
    public async Task AdjacenciasNaoIncluemSegundoSalto()
    {
        using var client = await Cliente("gestor-mobile");
        using var response = await client.GetAsync("/localizacoes/101/adjacentes/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("101", json.RootElement.GetProperty("localizacaoOrigemId")
            .GetString());
        var locais = json.RootElement.GetProperty("adjacentes");
        Assert.Equal(1, locais.GetArrayLength());
        Assert.Equal("102", locais[0]
            .GetProperty("localizacaoId")
            .GetString());
    }

    [Theory]
    [InlineData(0, 400, "PEDIDO_INVALIDO")]
    [InlineData(-1, 400, "PEDIDO_INVALIDO")]
    [InlineData(999999, 404, "NAO_ENCONTRADO")]
    public async Task ErrosSeguemContrato(long id, int status, string codigo)
    {
        using var client = await Cliente("gestor-web");
        using var response = await client.GetAsync($"/localizacoes/{id}/stock");

        Assert.Equal(status, (int)response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(codigo, json.RootElement.GetProperty("codigo")
            .GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId")
            .GetString()));
    }
}