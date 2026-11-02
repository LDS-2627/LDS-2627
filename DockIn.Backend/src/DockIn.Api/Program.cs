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

    options.JsonSerializerOptions.Converters.Add(new InteiroComoNumero());
    options.JsonSerializerOptions.Converters.Add(new InstanteUtc());

    // IDs e quantidades chegam como string ou número e saem sempre como string.
    options.JsonSerializerOptions.NumberHandling =
        JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString;

    options.JsonSerializerOptions.RespectRequiredConstructorParameters = true;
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
