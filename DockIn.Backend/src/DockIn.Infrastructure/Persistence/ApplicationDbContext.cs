using DockIn.Domain.Entidades;
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

/// <summary>Mapeamentos de leitura das tabelas comuns, criadas pelas issues responsáveis.</summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();
    public DbSet<Armazem> Armazens => Set<Armazem>();
    public DbSet<Artigo> Artigos => Set<Artigo>();



    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("public");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
