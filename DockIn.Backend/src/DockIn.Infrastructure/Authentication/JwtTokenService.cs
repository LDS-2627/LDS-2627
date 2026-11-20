using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Domain.Entidades;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace DockIn.Infrastructure.Authentication;

public class JwtTokenService : ITokenService
{
    private readonly string _chave;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _duracaoMinutos;

    public JwtTokenService(IConfiguration configuration)
    {
        var chave = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(chave) || Encoding.UTF8.GetByteCount(chave) < 32)
        {
            throw new InvalidOperationException("Configurar Jwt:Key com pelo menos 32 bytes.");
        }

        _duracaoMinutos = configuration.GetValue<int?>("Jwt:DuracaoMinutos") ?? 30;
        if (_duracaoMinutos <= 0)
        {
            throw new InvalidOperationException("Jwt:DuracaoMinutos deve ser positivo.");
        }

        _chave = chave;
        _issuer = configuration["Jwt:Issuer"] ?? "DockIn";
        _audience = configuration["Jwt:Audience"] ?? "DockInClientes";
    }

    public TokenGerado Criar(Utilizador utilizador)
    {
        ArgumentNullException.ThrowIfNull(utilizador);
        if (!utilizador.Ativo || utilizador.Id <= 0)
        {
            throw new InvalidOperationException("Só é possível emitir tokens para contas ativas e persistidas.");
        }

        var agora = DateTime.UtcNow;
        var tokenId = Guid.NewGuid().ToString("N");
        var expiraEm = agora.AddMinutes(_duracaoMinutos);
        var descricao = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, utilizador.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Email, utilizador.EmailNormalizado),
                new Claim(ClaimTypes.Role, utilizador.Perfil.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, tokenId)
            }),
            Issuer = _issuer,
            Audience = _audience,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = expiraEm,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_chave)), SecurityAlgorithms.HmacSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        return new TokenGerado
        {
            Id = tokenId,
            Valor = handler.WriteToken(handler.CreateToken(descricao)),
            ExpiraEm = new DateTimeOffset(expiraEm)
        };
    }
}
