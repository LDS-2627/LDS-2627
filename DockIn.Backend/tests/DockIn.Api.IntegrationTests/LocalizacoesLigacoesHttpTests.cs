using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DockIn.Domain.Models;
using FluentAssertions;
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

    [Trait("TestCase", "TC-IT-API-47027")]
    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("operador-mobile", HttpStatusCode.Forbidden)]
    [InlineData("gestor-mobile", HttpStatusCode.Forbidden)]
    [InlineData("licitador-web", HttpStatusCode.Forbidden)]
    public async Task ListarLocalizacoes_ComPerfisEPlataformas_AplicaPermissoes(string? token, HttpStatusCode esperado)
    {
        using var client = await Cliente(token);

        (await client.GetAsync("/localizacoes")).StatusCode.Should().Be(esperado);
        (await client.GetAsync("/ligacoes")).StatusCode.Should().Be(esperado);
    }

    // F006: o Gestor de Stock escolhe o destino da alocação, por isso lê as localizações na Web.
    [Trait("TestCase", "TC-IT-API-47048")]
    [Fact]
    public async Task ListarLocalizacoes_ComGestorNaWeb_Devolve200()
    {
        // Arrange
        _factory.LocalizacaoRepositoryMock.Setup(r => r.ListarAsync(1, 30, 1, true)).ReturnsAsync(([_a], 1L));
        using var client = await Cliente("gestor-web");

        // Act
        using var response = await client.GetAsync("/localizacoes?armazemId=1&ativa=true");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    // A gestão de localizações e as ligações continuam reservadas ao Administrador.
    [Trait("TestCase", "TC-IT-API-47049")]
    [Theory]
    [InlineData("GET", "/ligacoes")]
    [InlineData("POST", "/localizacoes")]
    public async Task Localizacoes_ComGestorNaWebForaDaLeitura_Devolve403(string metodo, string caminho)
    {
        // Arrange
        using var client = await Cliente("gestor-web");
        using var pedido = new HttpRequestMessage(new HttpMethod(metodo), caminho)
        {
            Content = JsonContent.Create(new { armazemId = "1", codigo = "C", tipo = "Rack" }),
        };

        // Act
        using var response = await client.SendAsync(pedido);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Trait("TestCase", "TC-IT-API-47026")]
    [Fact]
    public async Task ListarLocalizacoes_ComFiltroDeArmazem_DevolvePaginaComIdsEmTexto()
    {
        _factory.LocalizacaoRepositoryMock.Setup(r => r.ListarAsync(1, 30, 1, true)).ReturnsAsync(([_a], 1L));
        using var client = await Cliente("administrador-web");

        var pagina = await client.GetFromJsonAsync<JsonElement>("/localizacoes?armazemId=1&ativa=true");

        pagina.GetProperty("total").GetString().Should().Be("1");
        var item = pagina.GetProperty("itens")[0];
        item.GetProperty("localizacaoId").GetString().Should().Be("10");
        item.GetProperty("armazemId").GetString().Should().Be("1");
    }

    [Trait("TestCase", "TC-IT-API-47025")]
    [Fact]
    public async Task CriarLocalizacao_ComDadosValidos_Devolve201ComLocation()
    {
        _factory.LocalizacaoRepositoryMock.Setup(r => r.AdicionarAsync(It.IsAny<Localizacao>()))
            .Callback((Localizacao l) => ComId(l, 30))
            .Returns(Task.CompletedTask);
        using var client = await Cliente("administrador-web");

        using var response = await client.PostAsJsonAsync("/localizacoes", new { armazemId = "1", codigo = " C ", tipo = "Rack" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/localizacoes/30");
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("codigo").GetString().Should().Be("C");
    }

    [Trait("TestCase", "TC-IT-API-47024")]
    [Fact]
    public async Task AlterarEstadoLocalizacao_ComCampoDesconhecido_Devolve400()
    {
        using var client = await Cliente("administrador-web");

        using var response = await client.PutAsJsonAsync("/localizacoes/10/estado", new { ativo = true });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Trait("TestCase", "TC-IT-API-47023")]
    [Fact]
    public async Task AssegurarLigacao_ComPedidosRepetidosERemocao_MantemIdempotenciaEDevolve204()
    {
        var ligacao = LigacaoLocalizacao.Criar(_a, _b);
        _factory.LigacaoRepositoryMock.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(ligacao);
        _factory.LigacaoRepositoryMock.Setup(r => r.RemoverAsync(ligacao)).Returns(Task.CompletedTask);
        using var client = await Cliente("administrador-web");

        using var primeira = await client.PutAsync("/ligacoes/10/20", null);
        using var segunda = await client.PutAsync("/ligacoes/10/20", null);
        using var remocao = await client.DeleteAsync("/ligacoes/10/20");

        primeira.StatusCode.Should().Be(HttpStatusCode.OK);
        segunda.StatusCode.Should().Be(HttpStatusCode.OK);
        (await segunda.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("localizacaoBId").GetString().Should().Be("20");
        remocao.StatusCode.Should().Be(HttpStatusCode.NoContent);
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
