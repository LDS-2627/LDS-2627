using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace DockIn.Api.Authentication;

public static class DependencyInjection
{
    public static IServiceCollection AddDockInAuthentication(this IServiceCollection services,
        IConfiguration configuration)
    {
        var chave = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(chave) || Encoding.UTF8.GetByteCount(chave) < 32)
        {
            throw new InvalidOperationException(nameof(chave));
        }

        var issuer = configuration["Jwt:Issuer"] ?? "DockIn";
        var audience = configuration["Jwt:Audience"] ?? "DockInClientes";

        services.AddAuthorization(options =>
        {
            options.AddPolicy("PesquisaInventario", policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    (context.User.IsInRole("GestorStock") && context.User.FindFirstValue("plataforma") == "Web") ||
                    (context.User.IsInRole("Operador") && context.User.FindFirstValue("plataforma") == "Mobile")));
            options.AddPolicy("CriarLicitacao", policy => policy.RequireAuthenticatedUser()
                .RequireRole("GestorStock").RequireClaim("plataforma", "Web"));

            options.AddPolicy("Administrador", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("Administrador")
                .RequireClaim("plataforma", "Web"));

            options.AddPolicy("GestorWeb", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("GestorStock")
                .RequireClaim("plataforma", "Web"));

            options.AddPolicy("GestorStock", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("GestorStock")
                .RequireClaim("plataforma", "Web", "Mobile"));

            options.AddPolicy("OperadorMobile", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("Operador")
                .RequireClaim("plataforma", "Mobile"));

            options.AddPolicy("LicitadorWeb", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("Licitador")
                .RequireClaim("plataforma", "Web"));
        });
        services.AddScoped<ValidarSessaoEvents>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = true;
                options.EventsType = typeof(ValidarSessaoEvents);
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(chave)),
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
            });

        return services;
    }
}