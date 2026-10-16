using Microsoft.EntityFrameworkCore;
using DockIn.Domain.Models;

namespace DockIn.Infrastructure.Persistence;

/// <summary>
/// I019: mapeamento de 13 relações persistentes: 12 classes de domínio e o catálogo unidade_medida.
/// Requer as entidades/enums do modelo de classes m2 e o provider Npgsql EF Core 10.
/// Ajustar os dois namespaces Domain acima quando as classes forem integradas.
/// Este ficheiro configura o modelo; criar/aplicar migrations é um passo posterior.
/// </summary>

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Artigo> Artigos => Set<Artigo>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("public");
        
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
