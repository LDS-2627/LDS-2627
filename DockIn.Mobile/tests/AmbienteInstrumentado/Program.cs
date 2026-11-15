using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Authentication;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var ligacao = Environment.GetEnvironmentVariable("MOBILE_TEST_DB")
    ?? throw new InvalidOperationException("Falta MOBILE_TEST_DB para a base descartável.");
if (new NpgsqlConnectionStringBuilder(ligacao).Database != "dockin_mobile_test")
    throw new InvalidOperationException("O seed só é permitido na base dockin_mobile_test.");

await using var contexto = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql(ligacao, postgres => postgres.SetPostgresVersion(18, 0))
    .UseSnakeCaseNamingConvention().Options);
await contexto.Database.MigrateAsync();

var hasher = new PalavraPasseService();
void AdicionarConta(string nome, string email, Perfil perfil, bool ativa = true)
{
    var utilizador = Utilizador.Criar(nome, email, perfil);
    utilizador.SetPasswordHash(hasher.GerarHash(utilizador, "MobileTeste!2026"));
    if (!ativa) utilizador.Desativar();
    contexto.Utilizadores.Add(utilizador);
}

AdicionarConta("Gestor Mobile", "gestor.mobile@dockin.test", Perfil.GestorStock);
AdicionarConta("Operador Mobile", "operador.mobile@dockin.test", Perfil.Operador);
AdicionarConta("Administrador Mobile", "admin.mobile@dockin.test", Perfil.Administrador);
AdicionarConta("Licitador Mobile", "licitador.mobile@dockin.test", Perfil.Licitador);
AdicionarConta("Gestor Inativo", "inativo.mobile@dockin.test", Perfil.GestorStock, false);
await contexto.SaveChangesAsync();
await contexto.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "DadosMobile.sql")));
Console.WriteLine("Migrações oficiais e dados Mobile preparados na base descartável.");
