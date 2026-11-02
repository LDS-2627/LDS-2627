using DockIn.Domain.Entidades;
using DockIn.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();

    public DbSet<Armazem> Armazens => Set<Armazem>();

    public DbSet<Artigo> Artigos => Set<Artigo>();
    public DbSet<Licitacao> Licitacoes => Set<Licitacao>();
    public DbSet<Proposta> Propostas => Set<Proposta>();

    public DbSet<Localizacao> Localizacoes => Set<Localizacao>();

    public DbSet<LigacaoLocalizacao> Ligacoes => Set<LigacaoLocalizacao>();

    public DbSet<Lote> Lotes => Set<Lote>();

    public DbSet<StockLocalizacao> StocksLocalizacao => Set<StockLocalizacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("public");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}