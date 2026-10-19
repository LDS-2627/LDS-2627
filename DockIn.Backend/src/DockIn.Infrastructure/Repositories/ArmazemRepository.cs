using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ArmazemRepository : IArmazemRepository
{
    private readonly ApplicationDbContext _context;

    public ArmazemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Armazem?> ObterPorIdAsync(long id)
    {
        return _context.Armazens
            .FirstOrDefaultAsync(armazem => armazem.Id == id);
    }

    public async Task AdicionarAsync(Armazem armazem)
    {
        await _context.Armazens.AddAsync(armazem);

        await _context.SaveChangesAsync();
    }

    public async Task AtualizarAsync(Armazem armazem)
    {
        _context.Armazens.Update(armazem);

        await _context.SaveChangesAsync();
    }

    public async Task<(IEnumerable<Armazem> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        string? pesquisa,
        bool? ativo)
    {
        if (numeroPagina < 1 || tamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                numeroPagina < 1
                    ? nameof(numeroPagina)
                    : nameof(tamanhoPagina),
                "Os parâmetros de paginação são inválidos.");
        }

        IQueryable<Armazem> query = _context.Armazens
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pesquisa))
        {
            var termo = pesquisa.Trim().ToLowerInvariant();

            query = query.Where(armazem =>
                armazem.Nome.ToLower().Contains(termo));
        }

        if (ativo.HasValue)
        {
            query = query.Where(armazem =>
                armazem.Ativo == ativo.Value);
        }

        var total = await query.LongCountAsync();

        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
        {
            return (Array.Empty<Armazem>(), total);
        }

        var itens = await query
            .OrderBy(armazem => armazem.Nome)
            .ThenBy(armazem => armazem.Id)
            .Skip(checked((int)deslocamento))
            .Take(tamanhoPagina)
            .ToListAsync();

        return (itens, total);
    }
}