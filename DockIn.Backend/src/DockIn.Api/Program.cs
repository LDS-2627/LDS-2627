using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DockIn.Api.Controllers;
using DockIn.Application.Interfaces;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;

DotNetEnv.Env.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DockIn");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Configurar ConnectionStrings__DockIn antes de utilizar a base de dados.");

    options.UseNpgsql(connectionString, postgres => postgres.SetPostgresVersion(18, 0))
        .UseSnakeCaseNamingConvention();
});

var chaveJwt = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "Configurar Jwt:Key antes de iniciar a API.");

var issuer = builder.Configuration["Jwt:Issuer"] ?? "DockIn";
var audience = builder.Configuration["Jwt:Audience"] ?? "DockInClientes";

if (Encoding.UTF8.GetByteCount(chaveJwt) < 32)
{
    throw new InvalidOperationException(
        "A chave JWT deve ter pelo menos 32 bytes.");
}

builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddAuthorization();

builder.Services.AddScoped<
    IPasswordHasher<Utilizador>,
    PasswordHasher<Utilizador>>();

builder.Services.AddScoped<AuthService>(provider =>
    new AuthService(
        provider.GetRequiredService<IUtilizadorRepository>(),
        provider.GetRequiredService<IPasswordHasher<Utilizador>>(),
        chaveJwt,
        issuer,
        audience));

// Falta registar aqui a implementação real de IUtilizadorRepository.
// Esse registo será acrescentado quando existir o repositório.

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(chaveJwt)),

            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ClockSkew = TimeSpan.Zero,

            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var tokenId = context.Principal?
                    .FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

                var idTexto = context.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var cache = context.HttpContext.RequestServices
                    .GetRequiredService<IMemoryCache>();

                if (string.IsNullOrWhiteSpace(tokenId) ||
                    !long.TryParse(idTexto, out var id) ||
                    !cache.TryGetValue<SessaoAutenticada>(
                        $"sessao:{tokenId}", out var sessao) ||
                    sessao == null ||
                    sessao.UtilizadorId != id)
                {
                    context.Fail("Sessão inválida ou revogada.");
                    return;
                }

                var repo = context.HttpContext.RequestServices
                    .GetRequiredService<IUtilizadorRepository>();

                var utilizador = await repo.ObterUserId(id);

                if (utilizador == null ||
                    !utilizador.Ativo ||
                    utilizador.Perfil.ToString() != sessao.Perfil)
                {
                    cache.Remove($"sessao:{tokenId}");
                    context.Fail("Conta indisponível ou perfil alterado.");
                    return;
                }

                var identidade = context.Principal?.Identity
                    as ClaimsIdentity;

                identidade?.AddClaim(new Claim(
                    "plataforma", sessao.Plataforma));
            }
        };
    });

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
}