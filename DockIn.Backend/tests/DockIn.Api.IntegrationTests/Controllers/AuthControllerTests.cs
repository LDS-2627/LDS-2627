using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces.Auth;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace DockIn.Api.IntegrationTests.Controllers;

[Trait("Categoria", "Integracao")]
public class AuthControllerTests
{
    [Trait("TestCase", "TC-IT-API-47014")]
    [Fact]
    public async Task Login_ComCredenciaisValidas_Devolve200ComSessaoDoServico()
    {
        var dto = new LoginDTO { Email = "admin@dockin.local", PalavraPasse = "segredo", Plataforma = "Web" };
        var sessao = new SessaoRespostaDTO { AccessToken = "token-do-servico", TokenType = "Bearer" };
        var service = new Mock<IAuthService>(MockBehavior.Strict);
        service.Setup(x => x.LoginAsync(It.Is<LoginDTO>(d =>
            d.Email == dto.Email && d.PalavraPasse == dto.PalavraPasse && d.Plataforma == dto.Plataforma)))
            .ReturnsAsync(sessao);
        using var factory = new DockInApiFactory();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddSingleton(service.Object);
        }));
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync("/auth/sessoes", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        var resultado = await response.Content.ReadFromJsonAsync<SessaoRespostaDTO>();
        resultado.Should().BeEquivalentTo(sessao);
        service.Verify(x => x.LoginAsync(It.Is<LoginDTO>(d =>
            d.Email == dto.Email && d.PalavraPasse == dto.PalavraPasse && d.Plataforma == dto.Plataforma)), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-IT-API-47013")]
    [Fact]
    public async Task Logout_ComJti_DelegaRevogacaoEDevolve204()
    {
        using var factory = new DockInApiFactory();
        var token = await factory.CriarTokenAsync("administrador-web");
        var jti = new JwtSecurityTokenHandler().ReadJwtToken(token).Id;
        var service = new Mock<IAuthService>(MockBehavior.Strict);
        service.Setup(x => x.ValidarAsync(jti, 4)).ReturnsAsync(new SessaoAutenticada
        {
            UtilizadorId = 4,
            Perfil = "Administrador",
            Plataforma = "Web"
        });
        service.Setup(x => x.Logout(jti));
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddSingleton(service.Object);
        }));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.DeleteAsync("/auth/sessao");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        service.Verify(x => x.ValidarAsync(jti, 4), Times.Once);
        service.Verify(x => x.Logout(jti), Times.Once);
        service.VerifyNoOtherCalls();
    }
}
