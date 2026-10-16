using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    private const string CatalogoUnidades = "UnidadeMedidaCatalogo";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("public");
    }
}
