using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DockIn.Api.IntegrationTests.Fixtures;
using FluentAssertions;

namespace DockIn.Api.IntegrationTests;

// I095 — critério 6, sobre PostgreSQL real: perfis numéricos, paginação extrema e último Administrador ativo.
// Classe própria para ter um contentor só seu: estes testes alteram contas.
// Dados (InventarioApiFactory): um único Administrador ativo (administrador-web) e 5 artigos.
[Trait("Issue", "I095")]
public sealed class RobustezHttpTests(InventarioApiFactory factory) : IClassFixture<InventarioApiFactory>
{
    private const int PaginaMaxima = int.MaxValue;

    private async Task<string> IdDaContaAsync(HttpClient admin, string nome)
    {
        using var json = JsonDocument.Parse(await admin.GetStringAsync($"/utilizadores?pesquisa={nome}"));
        return json.RootElement.GetProperty("itens").EnumerateArray()
            .Single(u => u.GetProperty("nome").GetString() == nome)
            .GetProperty("id").GetString()!;
    }

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");

    // (int.MaxValue − 1) × 100 não cabe num int: sem a correção, a conta dava a volta e acabava em 500.
    // Onde o service já limita o deslocamento, a resposta é 400; onde não limita, é uma página vazia.
    [Theory, Trait("TestCase", "TC-IT-API-9508"), Trait("Area", "API")]
    [InlineData("administrador-web", "/catalogo/artigos", HttpStatusCode.OK)]
    [InlineData("gestor-web", "/armazens/10/localizacoes", HttpStatusCode.OK)]
    [InlineData("gestor-web", "/inventario/artigos", HttpStatusCode.BadRequest)]
    [InlineData("gestor-web", "/inventario/existencias", HttpStatusCode.BadRequest)]
    public async Task Listar_ComPaginaMaximaETamanhoMaximo_NuncaDevolve500(
        string conta, string caminho, HttpStatusCode esperado)
    {
        // Arrange
        using var client = await factory.ClienteAsync(conta);

        // Act
        using var resposta = await client.GetAsync($"{caminho}?numeroPagina={PaginaMaxima}&tamanhoPagina=100");

        // Assert
        resposta.StatusCode.Should().Be(esperado);
    }

    [Fact, Trait("TestCase", "TC-IT-API-9509"), Trait("Area", "API")]
    public async Task ListarArtigosDoCatalogo_ComPaginaMaxima_DevolvePaginaVaziaComOTotal()
    {
        // Arrange
        using var client = await factory.ClienteAsync("administrador-web");

        // Act
        using var resposta = await client.GetAsync($"/catalogo/artigos?numeroPagina={PaginaMaxima}&tamanhoPagina=100");

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("itens").GetArrayLength().Should().Be(0);
        json.RootElement.GetProperty("total").GetString().Should().Be("5");
    }

    [Theory, Trait("TestCase", "TC-IT-ACC-9501"), Trait("Area", "ACC")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("99")]
    [InlineData("-1")]
    public async Task AlterarPerfil_ComPerfilNumericoEmTexto_Devolve422SemAlterarAConta(string perfil)
    {
        // Arrange
        using var admin = await factory.ClienteAsync("administrador-web");
        var id = await IdDaContaAsync(admin, "licitador-web");

        // Act
        using var resposta = await admin.PutAsJsonAsync($"/utilizadores/{id}/perfil", new { perfil });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        using var conta = JsonDocument.Parse(await admin.GetStringAsync($"/utilizadores/{id}"));
        conta.RootElement.GetProperty("perfil").GetString().Should().Be("Licitador");
    }

    [Theory, Trait("TestCase", "TC-IT-ACC-9502"), Trait("Area", "ACC")]
    [InlineData("1")]
    [InlineData("\"1\"")]
    public async Task CriarUtilizador_ComPerfilNumerico_Devolve400(string perfil)
    {
        // Arrange
        using var admin = await factory.ClienteAsync("administrador-web");
        using var corpo = Json("{\"nome\":\"Numérico\",\"email\":\"numerico@i095.test\"," +
                               "\"palavraPasse\":\"SegredoTeste!2026\",\"perfil\":" + perfil + "}");

        // Act
        using var resposta = await admin.PostAsync("/utilizadores", corpo);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory, Trait("TestCase", "TC-IT-ACC-9503"), Trait("Area", "ACC")]
    [InlineData("estado", "{\"ativo\":false}")]
    [InlineData("perfil", "{\"perfil\":\"Operador\"}")]
    public async Task UltimoAdministradorAtivo_AoDesativarOuMudarPerfil_Devolve409EMantemAConta(
        string recurso, string corpo)
    {
        // Arrange
        using var admin = await factory.ClienteAsync("administrador-web");
        var id = await IdDaContaAsync(admin, "administrador-web");
        using var pedido = Json(corpo);

        // Act
        using var resposta = await admin.PutAsync($"/utilizadores/{id}/{recurso}", pedido);

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var erro = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        erro.RootElement.GetProperty("codigo").GetString().Should().Be("ULTIMO_ADMINISTRADOR");
        using var conta = JsonDocument.Parse(await admin.GetStringAsync($"/utilizadores/{id}"));
        conta.RootElement.GetProperty("ativo").GetBoolean().Should().BeTrue();
        conta.RootElement.GetProperty("perfil").GetString().Should().Be("Administrador");
    }

    // Limite: com 2 Administradores ativos, desativar um é aceite (volta a ficar 1).
    [Fact, Trait("TestCase", "TC-IT-ACC-9504"), Trait("Area", "ACC")]
    public async Task DesativarAdministrador_ComOutroAdministradorAtivo_Devolve200()
    {
        // Arrange
        using var admin = await factory.ClienteAsync("administrador-web");
        using var criado = await admin.PostAsJsonAsync("/utilizadores", new
        {
            nome = "Segundo administrador",
            email = "segundo-admin@i095.test",
            palavraPasse = "SegredoTeste!2026",
            perfil = "Administrador"
        });
        criado.EnsureSuccessStatusCode();
        using var novo = JsonDocument.Parse(await criado.Content.ReadAsStringAsync());
        var id = novo.RootElement.GetProperty("id").GetString();

        // Act
        using var resposta = await admin.PutAsJsonAsync($"/utilizadores/{id}/estado", new { ativo = false });

        // Assert
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("ativo").GetBoolean().Should().BeFalse();
    }
}
