using System.Text.Json.Serialization;
using DockIn.Api.Configuracao;
using DockIn.Domain.Exceptions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddProblemDetails();
builder.Services.AddI022(builder.Configuration);
builder.Services.AddAuthentication();
builder.Services.AddAuthorization(o => o.AddPolicy("AdministradorWeb", p =>
    p.RequireAuthenticatedUser().RequireRole("Administrador").RequireClaim("plataforma", "Web")));
// Integrar aqui o esquema e a validação de sessão/conta ativa da I020.
var app = builder.Build();
app.UseExceptionHandler(error => error.Run(async context =>
{
    var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var status = ex switch {
        CodigoLocalizacaoDuplicadoException or LigacaoDuplicadaException => 409,
        NotFoundException => 404,
        ArgumentException or DomainException => 400,
        _ => 500 };
    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status,
        Title = status < 500 ? ex?.Message : "Erro interno", Detail = null });
}));
app.UseRouting();
// Sem a autenticação comum não se dá acesso anónimo nem se produz um desafio sem esquema.
app.Use(async (context, next) =>
{
    if (context.GetEndpoint()?.Metadata.GetMetadata<IAuthorizeData>() is not null)
    {
        var provider = context.RequestServices.GetRequiredService<IAuthenticationSchemeProvider>();
        if (await provider.GetDefaultAuthenticateSchemeAsync() is null ||
            await provider.GetDefaultChallengeSchemeAsync() is null)
        {
            context.Response.StatusCode = 503;
            await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 503,
                Title = "Autenticação comum por configurar", Detail = "Integrar a I020 para utilizar os endpoints protegidos." });
            return;
        }
    }
    await next(context);
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
public partial class Program { }
