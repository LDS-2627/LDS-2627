using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DockIn.Api.Contratos.Auth;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController, Route("auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [AllowAnonymous, HttpPost("sessoes")]
    public async Task<ActionResult<SessaoRespostaDTO>> Login([FromBody] LoginRequest pedido)
    {
        return Ok(await auth.LoginAsync(pedido.ParaEntrada()));
    }

    [Authorize, HttpDelete("sessao")]
    public IActionResult Logout()
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti)
                  ?? throw new UnauthorizedAccessException("Sessão inválida.");
        auth.Logout(jti);
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public async Task<ActionResult<UtilizadorAutenticadoDTO>> ObterUtilizadorAtual()
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            throw new UnauthorizedAccessException("Sessão inválida.");
        }

        return Ok(await auth.ObterAtualAsync(id));
    }
}