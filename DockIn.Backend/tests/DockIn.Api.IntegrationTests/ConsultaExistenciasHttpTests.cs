using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace DockIn.Api.IntegrationTests;

public sealed class ConsultaExistenciasHttpTests(DockInApiFactory factory) : IClassFixture<DockInApiFactory>
{
    private HttpClient Cliente(string? token = null)
    {
        var client = factory.CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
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
        using var client = Cliente(token);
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
        using var client = Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("NAO_AUTENTICADO", json.RootElement.GetProperty("codigo").GetString());
    }

    [Theory]
    [InlineData("operador-mobile", "stock")]
    [InlineData("operador-mobile", "adjacentes/stock")]
    [InlineData("administrador-web", "stock")]
    [InlineData("administrador-web", "adjacentes/stock")]
    [InlineData("licitador-web", "stock")]
    [InlineData("licitador-web", "adjacentes/stock")]
    [InlineData("gestor-outra-plataforma", "stock")]
    [InlineData("gestor-outra-plataforma", "adjacentes/stock")]
    public async Task PerfilOuPlataformaNaoPermitidosDevolvem403(string token, string rota)
    {
        using var client = Cliente(token);
        using var response = await client.GetAsync($"/localizacoes/101/{rota}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("ACESSO_NEGADO", json.RootElement.GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task ContratoUsaStringsSemPerderPrecisao()
    {
        using var client = Cliente("gestor-web");
        using var response = await client.GetAsync("/localizacoes/101/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var local = json.RootElement;
        Assert.Equal("101", local.GetProperty("localizacaoId").GetString());
        Assert.Equal("10", local.GetProperty("armazemId").GetString());
        var linhas = local.GetProperty("existencias");
        var primeira = linhas[0];
        Assert.Equal("9007199254740993", primeira.GetProperty("stockLocalizacaoId").GetString());
        Assert.Equal("9007199254740993", primeira.GetProperty("versao").GetString());
        Assert.Equal("100", primeira.GetProperty("artigoId").GetString());
        Assert.Equal("200", primeira.GetProperty("loteId").GetString());
        Assert.Equal("3", primeira.GetProperty("quantidade").GetString());
        Assert.Equal("1.25", linhas[1].GetProperty("quantidade").GetString());
    }

    [Theory]
    [InlineData(102, false, true)]
    [InlineData(104, false, false)]
    public async Task ZeroEVazioSaoDistintos(long id, bool stock, bool registos)
    {
        using var client = Cliente("gestor-web");
        using var response = await client.GetAsync($"/localizacoes/{id}/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(stock, json.RootElement.GetProperty("temStock").GetBoolean());
        Assert.Equal(registos, json.RootElement.GetProperty("temRegistos").GetBoolean());
        if (id == 102)
        {
            Assert.False(json.RootElement.GetProperty("ativa").GetBoolean());
            Assert.Equal("0", json.RootElement.GetProperty("existencias")[0].GetProperty("quantidade").GetString());
        }
    }

    [Fact]
    public async Task AdjacenciasNaoIncluemSegundoSalto()
    {
        using var client = Cliente("gestor-mobile");
        using var response = await client.GetAsync("/localizacoes/101/adjacentes/stock");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("101", json.RootElement.GetProperty("localizacaoOrigemId").GetString());
        var locais = json.RootElement.GetProperty("adjacentes");
        Assert.Equal(1, locais.GetArrayLength());
        Assert.Equal("102", locais[0].GetProperty("localizacaoId").GetString());
    }

    [Theory]
    [InlineData(0, 400, "PEDIDO_INVALIDO")]
    [InlineData(-1, 400, "PEDIDO_INVALIDO")]
    [InlineData(999999, 404, "NAO_ENCONTRADO")]
    public async Task ErrosSeguemContrato(long id, int status, string codigo)
    {
        using var client = Cliente("gestor-web");
        using var response = await client.GetAsync($"/localizacoes/{id}/stock");
        Assert.Equal(status, (int)response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(codigo, json.RootElement.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }
}
