using DockIn.Domain.Entidades;
using DockIn.Infrastructure.ModelConfigs;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("public");

    }
}
