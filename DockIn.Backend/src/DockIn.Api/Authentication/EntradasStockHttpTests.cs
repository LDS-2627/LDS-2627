using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
namespace DockIn.Api.IntegrationTests;

// Integração real do pipeline HTTP/JWT/políticas/serviço/JSON; persistência substituída.
// A BD real é exercitada pela coleção Postman, não por estes testes.
public class EntradasStockHttpTests
{
    [Fact]
    public async Task OperadorMobile_RegistaEConsultaPeloLocation()
    {
        await using var app = new ApiEntrada();
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", app.Token());
        var response = await client.PostAsJsonAsync("/movimentos/entradas", new
        {
            localizacaoId = "101", quantidade = "2.500",
            novoLote = new { artigoId = "5", referencia = "LOTE-01", validade = "2027-01-30" }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.EndsWith("/movimentos/29", response.Headers.Location!.ToString());
        var resultado = await response.Content.ReadFromJsonAsync<MovimentoStockDTO>();
        Assert.Equal("5.5", resultado!.QuantidadeNova);
        Assert.Equal("7", resultado.UtilizadorId);
        var consulta = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        Assert.Equal(resultado, await consulta.Content.ReadFromJsonAsync<MovimentoStockDTO>());
    }

    [Fact]
    public async Task SemSessaoOuPlataformaErrada_NaoIniciaTransacao()
    {
        await using var app = new ApiEntrada();
        using var client = app.CreateClient();
        var body = new { localizacaoId = "101", quantidade = "2", loteId = "9" };
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/movimentos/entradas", body)).StatusCode);
        client.DefaultRequestHeaders.Authorization = new("Bearer", app.Token());
        app.Plataforma = "Web";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/movimentos/entradas", body)).StatusCode);
        app.Repository.Verify(x => x.IniciarAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class ApiEntrada : WebApplicationFactory<Program>
    {
        private const string Chave = "Chave_apenas_para_testes_I031_1234567890_ABC";
        public string Plataforma { get; set; } = "Mobile";
        public Mock<IEntradaStockRepository> Repository { get; } = new();
        protected override IHost CreateHost(IHostBuilder builder)
        {
            // A autenticação lê a configuração durante o arranque do Program.
            builder.ConfigureHostConfiguration(c => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = Chave, ["Jwt:Issuer"] = "TesteI031", ["Jwt:Audience"] = "TesteI031",
                ["ConnectionStrings:DockIn"] = "Host=127.0.0.1;Database=nao_utilizada;Username=teste",
                ["BootstrapAdmin:Enabled"] = "false"
            }));
            return base.CreateHost(builder);
        }
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureTestServices(services =>
            {
                var movimento = new MovimentoEntrada(29, 10, 7, "Entrada", 3m, 5.5m,
                    new DateTimeOffset(2026, 10, 16, 12, 0, 0, TimeSpan.Zero));
                var tx = new Mock<ITransacaoEntradaStock>();
                tx.Setup(x => x.ObterDestinoAsync(101, It.IsAny<CancellationToken>())).ReturnsAsync(new DestinoParaEntrada(true, true));
                tx.Setup(x => x.ObterArtigoAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(new ArtigoParaEntrada(5, "Litro", true, false));
                tx.Setup(x => x.CriarLoteAsync(5, "LOTE-01", It.IsAny<DateOnly?>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new LoteEntrada(9, 5, "LOTE-01", new DateOnly(2027, 1, 30)));
                tx.Setup(x => x.ObterOuCriarStockAsync(101, 9, It.IsAny<CancellationToken>())).ReturnsAsync(new StockEntrada(10, 1, 3m));
                tx.Setup(x => x.GuardarEntradaAsync(It.IsAny<StockEntrada>(), 5.5m, 7, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(movimento);
                tx.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
                Repository.Setup(x => x.IniciarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tx.Object);
                Repository.Setup(x => x.ObterMovimentoAsync(29, 7, It.IsAny<CancellationToken>())).ReturnsAsync(movimento);
                var auth = new Mock<IAuthService>();
                auth.Setup(x => x.ValidarAsync("sessao-i031", 7)).ReturnsAsync(() => new SessaoAutenticada
                    { UtilizadorId = 7, Perfil = "Operador", Plataforma = Plataforma });
                services.RemoveAll<IEntradaStockRepository>();
                services.AddSingleton(Repository.Object);
                services.RemoveAll<IAuthService>();
                services.AddSingleton(auth.Object);
            });
        }
        public string Token()
        {
            var handler = new JwtSecurityTokenHandler();
            return handler.WriteToken(handler.CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "7"),
                    new Claim(ClaimTypes.Role, "Operador"), new Claim(JwtRegisteredClaimNames.Jti, "sessao-i031") }),
                Issuer = "TesteI031", Audience = "TesteI031", Expires = DateTime.UtcNow.AddMinutes(5),
                SigningCredentials = new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Chave)), SecurityAlgorithms.HmacSha256)
            }));
        }
    }
}
