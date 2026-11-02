using System.Text.Json.Serialization;
using DockIn.Api.Authentication;
using DockIn.Api.Configuracao;
using DockIn.Api.Erros;
using DockIn.Api.Middleware;
using DockIn.Infrastructure;
using DockIn.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.UnmappedMemberHandling =
        JsonUnmappedMemberHandling.Disallow;

    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false));

    // IDs e quantidades podem chegar como string (como na documentação da API) ou como número.
    options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowReadingFromString;
});

builder.AddTratamentoErrosELogging();

builder.Services.AddAplicacao();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDockInAuthentication(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<LoggingPedidosMiddleware>();

if (app.Configuration.GetValue<bool>("BootstrapAdmin:Enabled"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AdministradorInicial>()
        .CriarAsync();
}

app.UseMiddleware<ExcecoesMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
}
