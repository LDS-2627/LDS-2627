using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly IUtilizadorRepository _utilizadorRepository;
    private readonly IMemoryCache _cache;

    public AuthController(
        AuthService authService,
        IUtilizadorRepository utilizadorRepository,
        IMemoryCache cache)
    {
        _authService = authService;
        _utilizadorRepository = utilizadorRepository;
        _cache = cache;
    }

    [AllowAnonymous]
    [HttpPost("sessoes")]
    public async Task<IActionResult> Login([FromBody] LoginDTO dto) {
        if (dto.Plataforma != "Web" && dto.Plataforma != "Mobile")
        {
            return BadRequest(new
            {
                codigo = "PEDIDO_INVALIDO",
                mensagem = "Plataforma inválida."
            });
        }

        Utilizador utilizador;

        try {
            utilizador = await _authService.LoginAsync(
                dto.Email, dto.PalavraPasse);
        }
        catch (UnauthorizedAccessException) {
            return Unauthorized(new
            {
                codigo = "NAO_AUTENTICADO",
                mensagem = "Credenciais inválidas ou conta indisponível."
            });
        }
        catch (ArgumentException){
            return BadRequest(new
            {
                codigo = "PEDIDO_INVALIDO",
                mensagem = "Email e palavra-passe obrigatórios."
            });
        }

        if (!PlataformaPermitida(utilizador.Perfil, dto.Plataforma)) {
            return StatusCode(StatusCodes.Status403Forbidden, new {
                codigo = "ACESSO_NEGADO",
                mensagem = "Perfil sem acesso à plataforma indicada."
            });
        }

        var token = _authService.GenerateToken(utilizador);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        var expiraEm = new DateTimeOffset(DateTime.SpecifyKind(jwt.ValidTo, DateTimeKind.Utc));

        var sessao = new SessaoAutenticada(utilizador.Id, utilizador.Perfil.ToString(), dto.Plataforma);

        _cache.Set($"sessao:{jwt.Id}", sessao, expiraEm);

        return Ok(new
        {
            accessToken = token,
            tokenType = "Bearer",
            expiraEm,
            utilizador = DadosPublicos(utilizador)
        });
    }

    [Authorize]
    [HttpDelete("sessao")]
    public IActionResult Logout() {
        
        var tokenId = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

        if (string.IsNullOrWhiteSpace(tokenId))
            return Unauthorized();

        _cache.Remove($"sessao:{tokenId}");

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> ObterUtilizadorAtual() {
        var idTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!long.TryParse(idTexto, out var id))
            return Unauthorized();

        var utilizador = await _utilizadorRepository.ObterUserId(id);

        if (utilizador == null)
            return Unauthorized();

        if (!utilizador.Ativo) {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                codigo = "ACESSO_NEGADO",
                mensagem = "Conta desativada."
            });
        }

        return Ok(DadosPublicos(utilizador));
    }

    private static bool PlataformaPermitida(Perfil perfil, string plataforma) {
        
        return perfil switch {
            Perfil.Administrador => plataforma == "Web",
            Perfil.GestorStock =>
                plataforma == "Web" || plataforma == "Mobile",
            Perfil.Operador => plataforma == "Mobile",
            Perfil.Licitador => plataforma == "Web",
            _ => false
        };
    }

    private static object DadosPublicos(Utilizador utilizador) {
        return new {
            id = utilizador.Id.ToString(
                CultureInfo.InvariantCulture),
            nome = utilizador.Nome,
            email = utilizador.EmailNormalizado,
            perfil = utilizador.Perfil.ToString(),
            ativo = utilizador.Ativo
        };
    }
}

public class LoginDTO
{
    [Required] [EmailAddress] public string Email { get; set; } = string.Empty;

    [Required] public string PalavraPasse { get; set; } = string.Empty;

    [Required] public string Plataforma { get; set; } = string.Empty;
}

public sealed record SessaoAutenticada(
    long UtilizadorId,
    string Perfil,
    string Plataforma);