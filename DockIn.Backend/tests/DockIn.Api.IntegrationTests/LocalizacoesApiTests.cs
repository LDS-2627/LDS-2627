using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text;
using DockIn.Application;
using DockIn.TestSupport;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
namespace DockIn.Api.IntegrationTests;
public class LocalizacoesApiTests
{
 [Fact]public async Task SemAutenticacaoRecebe401(){await using var f=new LocalizacoesApiFactory();var c=f.CreateClient(new(){BaseAddress=new Uri("https://localhost")});Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/localizacoes")).StatusCode);}
 [Theory][InlineData("Operador","Web")][InlineData("Administrador","Mobile")]
 public async Task PerfilOuPlataformaErradosRecebem403(string role,string plataforma){await using var f=new LocalizacoesApiFactory();var c=Cliente(f,role,plataforma);Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/localizacoes")).StatusCode);}
 [Fact]public async Task CriaERecusaCodigoDuplicado(){await using var f=new LocalizacoesApiFactory();var c=Cliente(f);var body="{\"armazemId\":\"1\",\"codigo\":\"A\",\"tipo\":\"Zona\"}";Assert.Equal(HttpStatusCode.Created,(await c.PostAsync("/localizacoes",Json(body))).StatusCode);Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsync("/localizacoes",Json(body))).StatusCode);}
 [Fact]public async Task EstadoOmitidoECampoArmazemNaEdicaoRecebem400(){await using var f=new LocalizacoesApiFactory();var c=Cliente(f);await c.PostAsync("/localizacoes",Json("{\"armazemId\":\"1\",\"codigo\":\"A\",\"tipo\":\"Zona\"}"));Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsync("/localizacoes/1/estado",Json("{}"))).StatusCode);Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsync("/localizacoes/1",Json("{\"armazemId\":\"2\",\"codigo\":\"B\",\"tipo\":\"Zona\"}"))).StatusCode);}
 static StringContent Json(string s)=>new(s,Encoding.UTF8,"application/json");
 static HttpClient Cliente(LocalizacoesApiFactory f,string role="Administrador",string plataforma="Web") {var c=f.CreateClient(new(){BaseAddress=new Uri("https://localhost")});c.DefaultRequestHeaders.Add("X-Test-Role",role);c.DefaultRequestHeaders.Add("X-Test-Plataforma",plataforma);return c;}
}
public sealed class LocalizacoesApiFactory : WebApplicationFactory<Program>
{
 protected override void ConfigureWebHost(IWebHostBuilder builder){builder.UseEnvironment("Testing");builder.ConfigureTestServices(s=>{s.RemoveAll<ILocalizacoesRepository>();s.AddSingleton<ILocalizacoesRepository,FakeLocalizacoesRepository>();s.AddAuthentication(o=>{o.DefaultAuthenticateScheme="Test";o.DefaultChallengeScheme="Test";o.DefaultForbidScheme="Test";}).AddScheme<AuthenticationSchemeOptions,TestAuthHandler>("Test",_=>{});});}
}

public sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> o,ILoggerFactory l,UrlEncoder e):AuthenticationHandler<AuthenticationSchemeOptions>(o,l,e)
{
 protected override Task<AuthenticateResult> HandleAuthenticateAsync(){if(!Request.Headers.TryGetValue("X-Test-Role",out var role))return Task.FromResult(AuthenticateResult.NoResult());var identidade=new ClaimsIdentity([new Claim(ClaimTypes.Role,role.ToString()),new Claim("plataforma",Request.Headers["X-Test-Plataforma"].ToString())],"Test");return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade),"Test")));}
}
