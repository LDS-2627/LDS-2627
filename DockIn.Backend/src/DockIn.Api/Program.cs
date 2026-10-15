using System.Text.Json.Serialization;
using DockIn.Api.Authentication;
using DockIn.Api.Erros;
using DockIn.Infrastructure;
using DockIn.Application.Interfaces;
using DockIn.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

// dotnet run pode ser chamado da raiz ou da pasta da API.
var envLocal = Path.Combine(Directory.GetCurrentDirectory(), ".env");
var envApi = Path.Combine(Directory.GetCurrentDirectory(), "src", "DockIn.Api", ".env");
if (File.Exists(envLocal)) DotNetEnv.Env.NoClobber().Load(envLocal);
else if (File.Exists(envApi)) DotNetEnv.Env.NoClobber().Load(envApi);
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAutorizacao, AutorizacaoAtual>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDockInAuthentication(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(new Problema(
        "PEDIDO_INVALIDO", "Verifique os dados enviados.", context.HttpContext.TraceIdentifier,
        context.ModelState.Where(x => x.Value?.Errors.Count > 0).ToDictionary(x => x.Key,
            x => x.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Valor inválido." : e.ErrorMessage).ToArray()))));
var app = builder.Build();
app.UseMiddleware<ExcecoesMiddleware>();
app.UseStatusCodePages(async context =>
{
    var http = context.HttpContext;
    await http.Response.WriteAsJsonAsync(new Problema("ERRO_HTTP", "Pedido não processado.", http.TraceIdentifier));
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
if (builder.Configuration.GetValue<bool>("BootstrapAdmin:Enabled"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AdministradorInicial>().CriarAsync();
}
app.Run();
public partial class Program { }
