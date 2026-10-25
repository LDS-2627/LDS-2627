using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DockIn.Api.Controllers;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace DockIn.Api.IntegrationTests;

// Testes UNITÁRIOS: chamadas diretas, como no BookFlaz; não executam middleware.
[Trait("Categoria", "Unitario")]
public class AuthControllerTests
{
    [Fact]
    public async Task Login_ComCredenciaisValidas_Devolve200ComSessaoDoServico()
    {
        var dto = new LoginDTO { Email = "admin@dockin.local", PalavraPasse = "segredo", Plataforma = "Web" };
        var sessao = new SessaoRespostaDTO { AccessToken = "token-do-servico", TokenType = "Bearer" };
        var service = new Mock<IAuthService>(MockBehavior.Strict);
        service.Setup(x => x.LoginAsync(dto)).ReturnsAsync(sessao);
        var controller = new AuthController(service.Object);

        var resultado = await controller.Login(dto);

        var ok = Assert.IsType<OkObjectResult>(resultado.Result);
        Assert.Equal(200, ok.StatusCode);
        Assert.Same(sessao, ok.Value);
        service.Verify(x => x.LoginAsync(dto), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [Fact]
    public void Logout_ComJti_DelegaRevogacaoEDevolve204()
    {
        var service = new Mock<IAuthService>(MockBehavior.Strict);
        service.Setup(x => x.Logout("sessao-123"));
        var controller = new AuthController(service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(JwtRegisteredClaimNames.Jti, "sessao-123")], "Teste"))
                }
            }
        };

        var resultado = controller.Logout();

        Assert.Equal(204, Assert.IsType<NoContentResult>(resultado).StatusCode);
        service.Verify(x => x.Logout("sessao-123"), Times.Once);
        service.VerifyNoOtherCalls();
    }
}