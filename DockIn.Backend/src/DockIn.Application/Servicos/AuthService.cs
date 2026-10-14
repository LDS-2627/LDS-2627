using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace DockIn.Application.Servicos;

public class AuthService
{
    private readonly IUtilizadorRepository _utilizadorRepository;
    private readonly IPasswordHasher<Utilizador> _hasher;
    private readonly string _tokenSecret;
    private readonly string _issuer;
    private readonly string _audience;

    public AuthService(
        IUtilizadorRepository utilizadorRepository,
        IPasswordHasher<Utilizador> hasher,
        string tokenSecret,
        string issuer,
        string audience) {
        
        _utilizadorRepository = utilizadorRepository ?? throw new ArgumentNullException(nameof(utilizadorRepository));

        _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));

        if (string.IsNullOrWhiteSpace(tokenSecret) || Encoding.UTF8.GetByteCount(tokenSecret) < 32) {
            throw new ArgumentException("A chave JWT deve ter pelo menos 32 bytes.", nameof(tokenSecret));
        }

        if (string.IsNullOrWhiteSpace(issuer))
            throw new ArgumentException("Issuer obrigatório.", nameof(issuer));

        if (string.IsNullOrWhiteSpace(audience))
            throw new ArgumentException("Audience obrigatória.", nameof(audience));

        _tokenSecret = tokenSecret;
        _issuer = issuer;
        _audience = audience;
    }

    public async Task<Utilizador> LoginAsync(string email, string password) {
        
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("O email é obrigatório.", nameof(email));

        if (string.IsNullOrWhiteSpace(password)) 
            throw new ArgumentException("A palavra-passe é obrigatória.", nameof(password));

        var utilizador = await _utilizadorRepository.ObterUserEmail(
            email.Trim().ToLowerInvariant());

        if (utilizador == null || string.IsNullOrWhiteSpace(utilizador.PasswordHash)) {
            throw new UnauthorizedAccessException("Credenciais inválidas.");
        }

        var resultado = _hasher.VerifyHashedPassword(utilizador, utilizador.PasswordHash,password);

        switch (resultado) {
            case PasswordVerificationResult.Failed:
                throw new UnauthorizedAccessException("Credenciais inválidas.");

            case PasswordVerificationResult.Success:
            case PasswordVerificationResult.SuccessRehashNeeded:
                if (!utilizador.Ativo)
                    throw new UnauthorizedAccessException("Conta desativada.");

                if (resultado ==
                    PasswordVerificationResult.SuccessRehashNeeded){
                    var novoHash = _hasher.HashPassword(utilizador, password);

                    utilizador.SetPasswordHash(novoHash);

                    await _utilizadorRepository.GuardarAlteracoes();
                }

                return utilizador;
            
            default:
                throw new UnauthorizedAccessException("Credenciais inválidas.");
        }
    }

    public string GenerateToken(Utilizador utilizador)
    {
        if (utilizador == null)
            throw new ArgumentNullException(nameof(utilizador));

        if (!utilizador.Ativo)
            throw new UnauthorizedAccessException("Conta desativada.");

        if (utilizador.Id <= 0)
            throw new ArgumentException("O utilizador deve ter um ID válido.",
                nameof(utilizador));

        var tokenHandler = new JwtSecurityTokenHandler();
        var chave = Encoding.UTF8.GetBytes(_tokenSecret);
        var agora = DateTime.UtcNow;

        var descricaoToken = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    utilizador.Id.ToString(
                        CultureInfo.InvariantCulture)),

                new Claim(
                    ClaimTypes.Email,
                    utilizador.EmailNormalizado),

                new Claim(
                    ClaimTypes.Role,
                    utilizador.Perfil.ToString()),

                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString("N"))
            }),

            Issuer = _issuer,
            Audience = _audience,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = agora.AddDays(7),

            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(chave),
                SecurityAlgorithms.HmacSha256)
        };

        var token = tokenHandler.CreateToken(descricaoToken);

        return tokenHandler.WriteToken(token);
    }
}