using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DockIn.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AdicionarInfrastutura(builder.Configuration);
builder.Services.AddControllers();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DockIn");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Configurar ConnectionStrings__DockIn antes de utilizar a base de dados.");
    }

    options.UseNpgsql(
        connectionString,
        postgres => postgres.SetPostgresVersion(18, 0))
        .UseSnakeCaseNamingConvention();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    await context.Database.EnsureCreatedAsync();
}

app.MapControllers();
app.Run();

public partial class Program
{
}