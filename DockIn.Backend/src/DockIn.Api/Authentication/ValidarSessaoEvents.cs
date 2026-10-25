using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using DockIn.Api.Erros;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Servicos;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace DockIn.Api.Authentication;

public sealed class ValidarSessaoEvents(IAuthService auth) : JwtBearerEvents
{
    private const string ContaInativa = "DockIn.ContaInativa";

    public override async Task TokenValidated(TokenValidatedContext context)
    {
        var jti = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        var idTexto = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(jti) || !long.TryParse(idTexto, out var id))
        {
            context.Fail("Sessão inválida.");
            return;
        }

        try
        {
            var sessao = await auth.ValidarAsync(jti, id);
            if (sessao == null)
            {
                context.Fail("Sessão inválida ou revogada.");
                return;
            }

            if (context.Principal?.Identity is ClaimsIdentity identidade)
                identidade.AddClaim(new Claim("plataforma", sessao.Plataforma));
        }
        catch (AcessoNegadoException)
        {
            context.HttpContext.Items[ContaInativa] = true;
            context.Fail("Conta desativada.");
        }
    }

    public override Task Challenge(JwtBearerChallengeContext context)
    {
        context.HandleResponse();
        var inativa = context.HttpContext.Items.ContainsKey(ContaInativa);
        context.Response.StatusCode = inativa ? 403 : 401;
        if (!inativa) context.Response.Headers["WWW-Authenticate"] = "Bearer";
        return context.Response.WriteAsJsonAsync(new Problema(inativa ? "ACESSO_NEGADO" : "NAO_AUTENTICADO",
            inativa ? "Conta desativada." : "Sessão ausente, inválida, expirada ou revogada.",
            context.HttpContext.TraceIdentifier));
    }

    public override Task Forbidden(ForbiddenContext context)
    {
        context.Response.StatusCode = 403;
        return context.Response.WriteAsJsonAsync(new Problema("ACESSO_NEGADO",
            "Não tem permissão para aceder a este recurso.", context.HttpContext.TraceIdentifier));
    }
}