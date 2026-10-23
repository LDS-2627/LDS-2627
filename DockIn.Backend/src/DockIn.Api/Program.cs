using System.Text.Json.Serialization;
using DockIn.Api.Authentication;
using DockIn.Api.Configuracao;
using DockIn.Api.Erros;
using DockIn.Api.Middleware;
using DockIn.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.UnmappedMemberHandling =
        JsonUnmappedMemberHandling.Disallow;

    options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false));
});

builder.Services.AddAplicacao();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddDockInAuthentication(builder.Configuration);

var app = builder.Build();
app.UseMiddleware<ExcecoesMiddleware>();
app.UseMiddleware<ErrosConsultaMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
}
