using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace DockIn.Infrastructure.IntegrationTests.Authentication;

public class AutenticacaoTests
{
    [Fact]
    public void HashMicrosoft_VerificaPasswordExataSemGuardarTextoSimples()
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", Perfil.Operador);
        var service = new PalavraPasseService();
        var hash = service.GerarHash(user, " segredo ");

        Assert.NotEqual(" segredo ", hash);
        Assert.Equal(ResultadoVerificacaoPalavraPasse.Valida, service.VerificarHash(user, hash, " segredo "));
        Assert.Equal(ResultadoVerificacaoPalavraPasse.Invalida, service.VerificarHash(user, hash, "segredo"));
        Assert.NotEqual(hash, service.GerarHash(user, " segredo "));
    }

    [Fact]
    public void JwtESessao_ValidamAssinaturaExpiracaoERevogacao()
    {
        const string chave = "chave-exclusiva-dos-testes-com-32-bytes-ou-mais";

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = chave,
            ["Jwt:Issuer"] = "DockIn",
            ["Jwt:Audience"] = "DockInClientes",
            ["Jwt:DuracaoMinutos"] = "30"
        }).Build();

        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Administrador);

        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user, 1L);

        var token = new JwtTokenService(config).Criar(user);
        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
            ValidateIssuer = true,
            ValidIssuer = "DockIn",
            ValidateAudience = true,
            ValidAudience = "DockInClientes",
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.Zero,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
        };

        var identity = handler.ValidateToken(token.Valor, parameters, out _);

        Assert.Equal("1", identity.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        Assert.Equal("Administrador", identity.FindFirst(ClaimTypes.Role)!.Value);
        Assert.InRange(token.ExpiraEm, DateTimeOffset.UtcNow.AddMinutes(29), DateTimeOffset.UtcNow.AddMinutes(31));

        var wrong = parameters.Clone();

        wrong.IssuerSigningKey =
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes("outra-chave-invalida-com-pelo-menos-32-bytes"));

        Assert.ThrowsAny<SecurityTokenException>(() => handler.ValidateToken(token.Valor, wrong, out _));

        var expirado = handler.CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Issuer = "DockIn",
            Audience = "DockInClientes",
            NotBefore = DateTime.UtcNow.AddHours(-2),
            Expires = DateTime.UtcNow.AddHours(-1),
            SigningCredentials = new SigningCredentials(parameters.IssuerSigningKey, SecurityAlgorithms.HmacSha256)
        });

        Assert.Throws<SecurityTokenExpiredException>(() => handler.ValidateToken(expirado, parameters, out _));

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var store = new SessoesStore(cache);
        var sessao = new SessaoAutenticada { UtilizadorId = 1, Perfil = "Administrador", Plataforma = "Web" };

        store.Criar(token.Id, sessao, token.ExpiraEm);

        Assert.Equal(1, store.Obter(token.Id)!.UtilizadorId);

        store.Remover(token.Id);

        Assert.Null(store.Obter(token.Id));

        store.Criar("expirada", sessao, DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Null(store.Obter("expirada"));
    }
}