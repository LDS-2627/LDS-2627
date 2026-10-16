using DockIn.Domain.Entidades;
using DockIn.Infrastructure.Persistence.ModelConfigs;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Utilizador> Utilizadores
    {
        get { return Set<Utilizador>(); }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("public");
        modelBuilder.ApplyConfiguration(new UtilizadorConfig());
    }
}