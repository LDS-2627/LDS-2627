using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Domain.Models;
using Moq;

namespace DockIn.Api.IntegrationTests;

public sealed class LocalizacoesLigacoesHttpTests : IClassFixture<DockInApiFactory>
{
    private readonly DockInApiFactory _factory;
    private readonly Localizacao _a = ComId(Localizacao.Criar(1, "A", "Rack"), 10);
    private readonly Localizacao _b = ComId(Localizacao.Criar(1, "B", "Rack"), 20);

    public LocalizacoesLigacoesHttpTests(DockInApiFactory factory)
    {
        _factory = factory;
        factory.ArmazemRepositoryMock.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(Armazem.Criar("Norte", null));
        factory.LocalizacaoRepositoryMock.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(_a);
        factory.LocalizacaoRepositoryMock.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(_b);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("operador-mobile", HttpStatusCode.Forbidden)]
    [InlineData("gestor-web", HttpStatusCode.Forbidden)]
    public async Task SoAdministradorWebAcede(string? token, HttpStatusCode esperado)
    {
        using var client = await Cliente(token);

        Assert.Equal(esperado, (await client.GetAsync("/localizacoes")).StatusCode);
        Assert.Equal(esperado, (await client.GetAsync("/ligacoes")).StatusCode);
    }

    [Fact]
    public async Task ListarDevolvePaginaComIdsEmTexto()
    {
        _factory.LocalizacaoRepositoryMock.Setup(r => r.ListarAsync(1, 30, 1, true)).ReturnsAsync(([_a], 1L));
        using var client = await Cliente("administrador-web");

        var pagina = await client.GetFromJsonAsync<JsonElement>("/localizacoes?armazemId=1&ativa=true");

        Assert.Equal("1", pagina.GetProperty("total").GetString());
        var item = pagina.GetProperty("itens")[0];
        Assert.Equal("10", item.GetProperty("localizacaoId").GetString());
        Assert.Equal("1", item.GetProperty("armazemId").GetString());
    }

    [Fact]
    public async Task CriarDevolve201ComLocation()
    {
        _factory.LocalizacaoRepositoryMock.Setup(r => r.AdicionarAsync(It.IsAny<Localizacao>()))
            .Callback((Localizacao l) => ComId(l, 30))
            .Returns(Task.CompletedTask);
        using var client = await Cliente("administrador-web");

        using var response = await client.PostAsJsonAsync("/localizacoes", new { armazemId = "1", codigo = " C ", tipo = "Rack" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/localizacoes/30", response.Headers.Location!.ToString());
        Assert.Equal("C", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString());
    }

    [Fact]
    public async Task CampoDesconhecidoNoEstadoRecusado()
    {
        using var client = await Cliente("administrador-web");

        using var response = await client.PutAsJsonAsync("/localizacoes/10/estado", new { ativo = true });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AssegurarLigacaoEIdempotenteERemoverDevolve204()
    {
        var ligacao = LigacaoLocalizacao.Criar(_a, _b);
        _factory.LigacaoRepositoryMock.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(ligacao);
        _factory.LigacaoRepositoryMock.Setup(r => r.RemoverAsync(ligacao)).Returns(Task.CompletedTask);
        using var client = await Cliente("administrador-web");

        using var primeira = await client.PutAsync("/ligacoes/10/20", null);
        using var segunda = await client.PutAsync("/ligacoes/10/20", null);
        using var remocao = await client.DeleteAsync("/ligacoes/10/20");

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segunda.StatusCode);
        Assert.Equal("20", (await segunda.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("localizacaoBId").GetString());
        Assert.Equal(HttpStatusCode.NoContent, remocao.StatusCode);
    }

    private async Task<HttpClient> Cliente(string? token)
    {
        var client = _factory.CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", await _factory.CriarTokenAsync(token));
        }

        return client;
    }

    // Simula o Id atribuído pela base de dados; o domínio não o expõe para escrita.
    private static T ComId<T>(T entidade, long id)
        where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entidade, id);
        return entidade;
    }
}
