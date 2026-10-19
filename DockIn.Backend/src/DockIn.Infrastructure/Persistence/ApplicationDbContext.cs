using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    public DbSet<Armazem> Armazens => Set<Armazem>();
    public DbSet<Artigo> Artigos => Set<Artigo>();
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("public");
        
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
