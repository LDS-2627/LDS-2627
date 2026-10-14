/*
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace DockIn.ContractTests;

// Executar apenas contra uma API e base de dados isoladas de teste.
// As contas de cada perfil devem existir antes da execução.
public sealed class I020ApiTests : IDisposable
{
    private readonly HttpClient client = new()
    {
        BaseAddress = new Uri(Required("DOCKIN_TEST_BASE_URL")),
        Timeout = TimeSpan.FromSeconds(30)
    };

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value : throw new InvalidOperationException($"Configurar {name} antes dos testes da API.");

    private static object Credentials(string profile, string platform) => new
    {
        email = Required($"DOCKIN_TEST_{profile}_EMAIL"),
        palavraPasse = Required($"DOCKIN_TEST_{profile}_PASSWORD"),
        plataforma = platform
    };

    private async Task<string> Login(string profile, string platform)
    {
        using var response = await client.PostAsJsonAsync("auth/sessoes", Credentials(profile, platform));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        AssertNoSecrets(json.RootElement);
        Assert.Equal("Bearer", json.RootElement.GetProperty("tokenType").GetString());
        var token = json.RootElement.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }

    private async Task Authenticate(string profile, string platform)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await Login(profile, platform));
    }

    private static void AssertNoSecrets(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
            foreach (var property in value.EnumerateObject())
            {
                var key = property.Name.Replace("_", "").ToLowerInvariant();
                Assert.DoesNotContain(key, new[] { "passwordhash", "palavrapasse", "password", "secret", "segredo" });
                AssertNoSecrets(property.Value);
            }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray()) AssertNoSecrets(item);
    }

    [Theory]
    [InlineData("ADMIN", "Web")]
    [InlineData("GESTOR", "Web")]
    [InlineData("GESTOR", "Mobile")]
    [InlineData("OPERADOR", "Mobile")]
    [InlineData("LICITADOR", "Web")]
    public async Task Login_ContaAtiva_PlataformaPermitida(string profile, string platform)
    {
        await Authenticate(profile, platform);
        using var response = await client.GetAsync("auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        AssertNoSecrets(json.RootElement);
        Assert.Equal(Required($"DOCKIN_TEST_{profile}_EMAIL").Trim().ToLowerInvariant(), json.RootElement.GetProperty("email").GetString());
        var expected = profile switch { "ADMIN" => "Administrador", "GESTOR" => "GestorStock", "OPERADOR" => "Operador", _ => "Licitador" };
        Assert.Equal(expected, json.RootElement.GetProperty("perfil").GetString());
        Assert.True(json.RootElement.GetProperty("ativo").GetBoolean());
    }

    [Theory]
    [InlineData("ADMIN", "Mobile")]
    [InlineData("OPERADOR", "Web")]
    [InlineData("LICITADOR", "Mobile")]
    public async Task Login_PlataformaProibida_DeveRecusar(string profile, string platform)
    {
        using var response = await client.PostAsJsonAsync("auth/sessoes", Credentials(profile, platform));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_PasswordErrada_DeveRetornar401()
    {
        using var response = await client.PostAsJsonAsync("auth/sessoes", new
        {
            email = Required("DOCKIN_TEST_ADMIN_EMAIL"),
            palavraPasse = Guid.NewGuid().ToString("N"), plataforma = "Web"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("auth/me")]
    [InlineData("utilizadores")]
    public async Task Pedido_SemToken_DeveRetornar401(string path)
    {
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Pedido_TokenInventado_DeveRetornar401()
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token_inexistente");
        using var response = await client.GetAsync("utilizadores");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_DeveInvalidarTokenAnterior()
    {
        await Authenticate("ADMIN", "Web");
        using var logout = await client.DeleteAsync("auth/sessao");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        using var me = await client.GetAsync("auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Theory]
    [InlineData("OPERADOR", "Mobile")]
    [InlineData("GESTOR", "Web")]
    [InlineData("LICITADOR", "Web")]
    public async Task NaoAdministrador_NaoPodeListarNemCriarContas(string profile, string platform)
    {
        await Authenticate(profile, platform);
        using var list = await client.GetAsync("utilizadores");
        Assert.Equal(HttpStatusCode.Forbidden, list.StatusCode);
        var email = $"i020-negado-{Guid.NewGuid():N}@dockin.local";
        using var create = await client.PostAsJsonAsync("utilizadores", new
        { nome = "Conta negada", email, palavraPasse = "Teste!I020-123456", perfil = "Operador" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        // Confirma também que o pedido recusado não criou a conta.
        await Authenticate("ADMIN", "Web");
        using var query = await client.GetAsync($"utilizadores?pesquisa={Uri.EscapeDataString(email)}");
        Assert.Equal(HttpStatusCode.OK, query.StatusCode);
        using var json = JsonDocument.Parse(await query.Content.ReadAsStringAsync());
        Assert.Empty(json.RootElement.GetProperty("itens").EnumerateArray());
    }

    [Fact]
    public async Task Administrador_Listagem_DeveRetornar200SemSegredos()
    {
        await Authenticate("ADMIN", "Web");
        using var response = await client.GetAsync("utilizadores");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // Sem if: um erro nunca passa.
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = json.RootElement.GetProperty("itens");
        Assert.NotEmpty(items.EnumerateArray());
        AssertNoSecrets(json.RootElement);
    }

    [Fact]
    public async Task Administrador_CriaConta_Consulta_Edita_DesativaEReativa()
    {
        await Authenticate("ADMIN", "Web");
        var adminToken = client.DefaultRequestHeaders.Authorization;
        var email = $"i020-{Guid.NewGuid():N}@dockin.local";
        var password = "I020! " + Guid.NewGuid().ToString("N") + " ";
        using var create = await client.PostAsJsonAsync("utilizadores", new
        { nome = "Conta I020", email, palavraPasse = password, perfil = "Operador" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        AssertNoSecrets(created.RootElement);
        Assert.Equal("Operador", created.RootElement.GetProperty("perfil").GetString());
        Assert.True(created.RootElement.GetProperty("ativo").GetBoolean());
        var id = created.RootElement.GetProperty("id").ToString();
        Assert.False(string.IsNullOrWhiteSpace(id));
        var path = $"utilizadores/{Uri.EscapeDataString(id)}";
        try
        {
            using var detail = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
            using var detailJson = JsonDocument.Parse(await detail.Content.ReadAsStringAsync());
            Assert.Equal(email, detailJson.RootElement.GetProperty("email").GetString());
            AssertNoSecrets(detailJson.RootElement);

            using var duplicate = await client.PostAsJsonAsync("utilizadores", new
            { nome = "Duplicado", email = "  " + email.ToUpperInvariant() + "  ", palavraPasse = password, perfil = "Operador" });
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

            using var edit = await client.PutAsJsonAsync(path, new { nome = "Conta atualizada", email });
            Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
            using var edited = JsonDocument.Parse(await edit.Content.ReadAsStringAsync());
            Assert.Equal("Conta atualizada", edited.RootElement.GetProperty("nome").GetString());
            Assert.Equal("Operador", edited.RootElement.GetProperty("perfil").GetString());

            using var login = await client.PostAsJsonAsync("auth/sessoes", new { email, palavraPasse = password, plataforma = "Mobile" });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            using var session = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
            var userToken = session.RootElement.GetProperty("accessToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(userToken));
            using var disable = await client.PutAsJsonAsync(path + "/estado", new { ativo = false });
            Assert.Equal(HttpStatusCode.OK, disable.StatusCode);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userToken);
            using var denied = await client.GetAsync("auth/me");
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            client.DefaultRequestHeaders.Authorization = null;
            using var inactiveLogin = await client.PostAsJsonAsync("auth/sessoes", new { email, palavraPasse = password, plataforma = "Mobile" });
            Assert.Equal(HttpStatusCode.Forbidden, inactiveLogin.StatusCode);
            client.DefaultRequestHeaders.Authorization = adminToken;
            using var enable = await client.PutAsJsonAsync(path + "/estado", new { ativo = true });
            Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
            using var activeLogin = await client.PostAsJsonAsync("auth/sessoes", new { email, palavraPasse = password, plataforma = "Mobile" });
            Assert.Equal(HttpStatusCode.OK, activeLogin.StatusCode);
        }
        finally
        {
            client.DefaultRequestHeaders.Authorization = adminToken;
            using var cleanup = await client.PutAsJsonAsync(path + "/estado", new { ativo = false });
            Assert.Equal(HttpStatusCode.OK, cleanup.StatusCode);
        }
    }

    public void Dispose() => client.Dispose();
}
*/

