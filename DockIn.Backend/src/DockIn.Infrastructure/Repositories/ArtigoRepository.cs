
using DockIn.Application.Abstractions;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ArtigoRepository : IArtigoRepository
{
    private readonly ApplicationDbContext _context;

    public ArtigoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Artigo?> ObterPorIdAsync(long id)
    {
        return _context.Artigos
            .FirstOrDefaultAsync(artigo => artigo.Id == id);
    }

    public async Task<(IEnumerable<Artigo> Itens, long Total)>
        ListarAsync(
            int numeroPagina,
            int tamanhoPagina,
            string? pesquisa,
            bool? ativo)
    {

        IQueryable<Artigo> query = _context.Artigos
            .AsNoTracking()
            .Where(c => c.Nome.Contains(pesquisa ?? string.Empty));

        if (ativo.HasValue)
        {
            query = query.Where(artigo =>
                artigo.Ativo == ativo.Value);
        }

        var total = await query.LongCountAsync();

        var itens = await query
            .OrderBy(a => a.Nome)
            .ThenBy(a => a.Id)
            .Skip((numeroPagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync();

        return (itens, total);
    }

    public async Task AdicionarAsync(Artigo artigo)
    {
        await _context.Artigos.AddAsync(artigo);

        await _context.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Artigo artigo)
    {
        _context.Artigos.Update(artigo);
        await _context.SaveChangesAsync();
    }

    public Task<IEnumerable<UnidadeMedida>> ListarUnidadesAsync()
    {
        IEnumerable<UnidadeMedida> unidades =
            Enum.GetValues<UnidadeMedida>();

        return Task.FromResult(unidades);
    }

    public Task<bool> TemReferenciasAsync(long artigoId)
    {
        throw new NotImplementedException(
            "Falta consultar as referências a lotes e itens de licitação do artigo.");
    }

    public Task<Artigo?> ObterComBloqueioAsync(long id)
    {
        throw new NotImplementedException(
            "Falta implementar o bloqueio transacional do artigo em PostgreSQL.");
    }
}
