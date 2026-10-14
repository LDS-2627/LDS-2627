using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DockIn.Domain;
using DockIn.Application;
using DockIn.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<DockInContext>((services, options) => {
    var config = services.GetRequiredService<IConfiguration>();
    var connection = config.GetConnectionString("DockIn")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:DockIn nos User Secrets.");
    options.UseNpgsql(connection);
});
builder.Services.AddScoped<ILocalizacoesService, LocalizacoesService>();
builder.Services.AddScoped<ILocalizacoesRepository, LocalizacoesRepository>();
builder.Services.AddControllers().AddJsonOptions(o => {
    o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    o.JsonSerializerOptions.Converters.Add(new LongComoTexto());
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => {
    var key = builder.Configuration["Jwt:SigningKey"]
        ?? throw new InvalidOperationException("Configure Jwt:SigningKey nos User Secrets.");
    if (Encoding.UTF8.GetByteCount(key) < 32)
        throw new InvalidOperationException("Jwt:SigningKey requer pelo menos 32 bytes.");
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new() {
        ValidateIssuer = true, ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "DockIn",
        ValidateAudience = true, ValidAudience = builder.Configuration["Jwt:Audience"] ?? "DockIn.Web",
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        RoleClaimType = "role", NameClaimType = "sub", ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization(o => o.AddPolicy("AdministradorWeb", p =>
    p.RequireAuthenticatedUser().RequireRole("Administrador").RequireClaim("plataforma", "Web")));
var app = builder.Build();
app.Use(async (context, next) => {
    try { await next(context); }
    catch (RegraException ex) {
        context.Response.StatusCode = ex.Status;
        await context.Response.WriteAsJsonAsync(new { codigo = ex.Codigo, mensagem = ex.Message }, context.RequestAborted);
    }
});
app.UseHttpsRedirection(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers(); app.Run();

public sealed class LongComoTexto : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String || !long.TryParse(reader.GetString(),
            NumberStyles.None, CultureInfo.InvariantCulture, out var valor)) throw new JsonException("O identificador deve ser uma string inteira de 64 bits.");
        return valor;
    }
    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString(CultureInfo.InvariantCulture));
}

public partial class Program { }
