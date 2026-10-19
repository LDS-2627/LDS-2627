using DockIn.Api.Authentication;
using DockIn.Api.Erros;
using DockIn.Api.Configuracao;
using DockIn.Api.Middleware;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.Add();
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
