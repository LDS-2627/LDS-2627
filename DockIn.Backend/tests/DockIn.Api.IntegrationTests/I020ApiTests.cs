using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
namespace DockIn.Api.IntegrationTests;
public class I020ApiTests
{
    [Fact]
    public async Task Sessao_LoginMeLogout_RecusaTokenRevogado()
    {
        using var factory=new DockInApiFactory();using var client=factory.CreateClient();
        var token=await Pedidos.Login(client);
        Pedidos.Bearer(client,token);
        var me=await client.GetAsync("/auth/me");Assert.Equal(HttpStatusCode.OK,me.StatusCode);
        var json=await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.String,json.GetProperty("id").ValueKind);
        Assert.Equal("Administrador",json.GetProperty("perfil").GetString());
        Assert.False(json.TryGetProperty("passwordHash",out _));
        Assert.Equal(HttpStatusCode.NoContent,(await client.DeleteAsync("/auth/sessao")).StatusCode);
        var recusado=await client.GetAsync("/auth/me");Assert.Equal(HttpStatusCode.Unauthorized,recusado.StatusCode);
        await Pedidos.Erro(recusado,"NAO_AUTENTICADO");
    }
    [Fact]
    public async Task Login_CredenciaisEPlataformaInvalidasNaoConcedemAcesso()
    {
        using var factory=new DockInApiFactory();using var client=factory.CreateClient();
        var erro=await client.PostAsJsonAsync("/auth/sessoes",new{email="administrador@dockin.local",palavraPasse="errada",plataforma="Web"});
        Assert.Equal(HttpStatusCode.Unauthorized,erro.StatusCode);await Pedidos.Erro(erro,"NAO_AUTENTICADO");
        var plataforma=await client.PostAsJsonAsync("/auth/sessoes",new{email="administrador@dockin.local",palavraPasse="Segredo!2026",plataforma="Mobile"});
        Assert.Equal(HttpStatusCode.Forbidden,plataforma.StatusCode);
        Pedidos.Bearer(client,await Pedidos.Login(client,"gestorstock"));
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/utilizadores")).StatusCode);
        // Desativação deve recusar uma sessão previamente válida.
        (await factory.Repo.ObterUserEmail("gestorstock@dockin.local"))!.Desativar();
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/auth/me")).StatusCode);
    }
}
internal static class Pedidos
{
    public static async Task<string> Login(HttpClient client,string perfil="administrador")
    {
        var result=await client.PostAsJsonAsync("/auth/sessoes",new{email=perfil+"@dockin.local",palavraPasse="Segredo!2026",plataforma="Web"});
        Assert.Equal(HttpStatusCode.OK,result.StatusCode);
        var json=await result.Content.ReadFromJsonAsync<JsonElement>();
        Assert.EndsWith("Z",json.GetProperty("expiraEm").GetString());
        return json.GetProperty("accessToken").GetString()!;
    }
    public static void Bearer(HttpClient client,string token)=>client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
    public static async Task Erro(HttpResponseMessage response,string codigo)
    {
        var json=await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(codigo,json.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("traceId").GetString()));
    }
}
