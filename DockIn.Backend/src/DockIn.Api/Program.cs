using DockIn.Api.Authentication;
using DockIn.Api.Configuracao;
using DockIn.Api.Erros;
using DockIn.Api.Middleware;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new Problema(
        "PEDIDO_INVALIDO", "Verifique os dados enviados.", context.HttpContext.TraceIdentifier,
        context.ModelState.Where(p => p.Value?.Errors.Count > 0).ToDictionary(p => p.Key,
            p => p.Value!.Errors.Select(_ => "Valor inválido.").ToArray()))));
builder.Services.Add(builder.Configuration);
builder.Services.AddAuthorization(o => o.AddPolicy("Administrador", p =>
    p.RequireAuthenticatedUser().RequireRole("Administrador").RequireClaim("plataforma", "Web")));

builder.Services.AddDockInAuthentication(builder.Configuration);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DockIn");

    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Configurar ConnectionStrings__DockIn antes de utilizar a base de dados.");

    options.UseNpgsql(
        connectionString,
        postgres => postgres.SetPostgresVersion(18, 0))
        .UseSnakeCaseNamingConvention();
});
app.UseExceptionHandler(error => error.Run(async context =>
{
    var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, codigo) = ex switch
    {
        CodigoLocalizacaoDuplicadoException or LigacaoDuplicadaException or ConflitoPersistenciaException => (409, "CONFLITO"),
        NotFoundException => (404, "NAO_ENCONTRADO"),
        ArgumentException => (400, "PEDIDO_INVALIDO"),
        DomainException => (422, "ENTIDADE_IMPROCESSAVEL"),
        _ => (500, "ERRO_INTERNO")
    };
    if (status == 500) app.Logger.LogError(ex, "Erro I022. TraceId: {TraceId}", context.TraceIdentifier);
    context.Response.StatusCode = status;
    await context.Response.WriteAsJsonAsync(new Problema(codigo,
        status < 500 ? ex?.Message ?? "Pedido recusado." : "Ocorreu um erro interno.", context.TraceIdentifier));
}));
app.UseStatusCodePages(async statusContext =>
{
    var http = statusContext.HttpContext;
    var codigo = http.Response.StatusCode switch
    {
        401 => "NAO_AUTENTICADO",
        403 => "ACESSO_NEGADO",
        404 => "NAO_ENCONTRADO",
        _ => "ERRO_HTTP"
    };
    await http.Response.WriteAsJsonAsync(new Problema(codigo, "Pedido não processado.", http.TraceIdentifier));
});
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
            await context.Response.WriteAsJsonAsync(new Problema("SERVICO_INDISPONIVEL", "Integrar a autenticação comum da I020 para utilizar os endpoints protegidos.", context.TraceIdentifier));
            return;
        }
    }
    await next(context);
});

var app = builder.Build();
app.UseMiddleware<ExcecoesMiddleware>();
app.UseMiddleware<ErrosConsultaMiddleware>();
app.UseAuthentication();
app.MapControllers();

app.Run();

public partial class Program
{
}
