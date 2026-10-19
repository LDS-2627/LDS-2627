using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using DockIn.Application.Abstractions;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace DockIn.Api.IntegrationTests;

public class ContratosTests
{
    [Fact]
    public async Task RotasIdsPaginacaoEstadoELigacaoIdempotente()
    {
        using var factory = new Factory(); using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Perfil", "Administrador");
        var a = await Criar(client, " A "); var b = await Criar(client, "B");
        Assert.Equal(JsonValueKind.String, a.GetProperty("id").ValueKind);
        Assert.Equal("A", a.GetProperty("codigo").GetString());
        var idA = a.GetProperty("id").GetString(); var idB = b.GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/localizacoes/" + idA)).StatusCode);
        var lista = await client.GetFromJsonAsync<JsonElement>("/localizacoes?numeroPagina=1&tamanhoPagina=30&armazemId=1&ativa=true");
        Assert.Equal("2", lista.GetProperty("total").GetString());
        Assert.Equal(2, lista.GetProperty("itens").GetArrayLength());
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/ligacoes/{idA}/{idB}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/ligacoes/{idA}/{idB}", new { })).StatusCode);
        Assert.Equal("1", (await client.GetFromJsonAsync<JsonElement>("/ligacoes")).GetProperty("total").GetString());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PutAsJsonAsync($"/ligacoes/{idB}/{idA}", new { })).StatusCode);
        var estado = await client.PutAsJsonAsync($"/localizacoes/{idA}/estado", new { ativa = false });
        Assert.Equal(HttpStatusCode.OK, estado.StatusCode);
        Assert.False((await estado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ativa").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/localizacoes/{idA}/estado", new { ativo = true })).StatusCode);
        var invalido = await client.PutAsJsonAsync($"/localizacoes/{idA}/estado", new { ativo = true });
        var erro = await invalido.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PEDIDO_INVALIDO", erro.GetProperty("codigo").GetString());
        Assert.False(string.IsNullOrWhiteSpace(erro.GetProperty("traceId").GetString()));
        Assert.True(erro.TryGetProperty("mensagem", out _));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/ligacoes/{idA}/{idB}")).StatusCode);
    }
    [Fact]
    public async Task IdentidadeObrigatoriaEPerfilRespeitado()
    {
        using var factory = new Factory(); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/localizacoes")).StatusCode);
        client.DefaultRequestHeaders.Add("X-Test-Perfil", "Operador");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/localizacoes")).StatusCode);
    }
    private static async Task<JsonElement> Criar(HttpClient client, string codigo)
    {
        var response = await client.PostAsJsonAsync("/localizacoes", new { armazemId = "1", codigo, tipo = "Rack" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); Assert.NotNull(response.Headers.Location);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILocalizacaoRepository>();
                services.RemoveAll<ILigacaoRepository>();
                services.RemoveAll<IArmazemRepository>();
                services.AddScoped<ILocalizacaoRepository, LocalizacaoRepository>();
                services.AddScoped<ILigacaoRepository, LigacaoRepository>();
                services.AddScoped<IArmazemRepository, ArmazemReferenciaRepository>();
                services.RemoveAll<DadosEmMemoria>();
                services.AddSingleton(new DadosEmMemoria(new (long Id, string Nome, bool Ativo)[] { (1, "Teste", true) }));
                services.AddAuthentication(o => { o.DefaultAuthenticateScheme = "Teste"; o.DefaultChallengeScheme = "Teste"; })
                    .AddScheme<AuthenticationSchemeOptions, Handler>("Teste", _ => { });
            });
        }
    }
    public sealed class Handler(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e)
        : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var perfil = Request.Headers["X-Test-Perfil"].ToString();
            if (string.IsNullOrEmpty(perfil)) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, perfil), new Claim("plataforma", "Web") }, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
