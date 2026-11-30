using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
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
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pesquisa))
        {
            var termo = pesquisa.Trim().ToLowerInvariant();

            query = query.Where(a =>
                a.Nome.ToLower().Contains(termo));
        }

        if (ativo.HasValue)
        {
            query = query.Where(a => a.Ativo == ativo.Value);
        }

        var total = await query.LongCountAsync();
        var (saltar, tirar) = Paginacao.Calcular(numeroPagina, tamanhoPagina, total);

        var itens = await query
            .OrderBy(a => a.Nome)
            .ThenBy(a => a.Id)
            .Skip(saltar)
            .Take(tirar)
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
        await using var transacao = await _context.Database.BeginTransactionAsync();
        var atual = await ObterComBloqueioAsync(artigo.Id)
                    ?? throw new NotFoundException("O artigo indicado não existe.");

        // Revalidar sob bloqueio: podem ter surgido referências desde a leitura do serviço.
        if (artigo.Unidade != atual.Unidade && await TemReferenciasAsync(artigo.Id))
            throw new ConflitoException("Não é possível alterar a unidade de um artigo em uso.", "UNIDADE_EM_USO");
        if (artigo.RequerValidade != atual.RequerValidade && await TemLotesAsync(artigo.Id))
            throw new ConflitoException("Não é possível alterar a exigência de validade de um artigo com lotes.",
                "VALIDADE_EM_USO");

        _context.Artigos.Update(artigo);
        await _context.SaveChangesAsync();
        await transacao.CommitAsync();
    }

    public Task<IEnumerable<UnidadeMedida>> ListarUnidadesAsync()
    {
        IEnumerable<UnidadeMedida> unidades =
            Enum.GetValues<UnidadeMedida>();

        return Task.FromResult(unidades);
    }

    public async Task<bool> TemReferenciasAsync(long artigoId)
    {
        if (await _context.Licitacoes.AnyAsync(l => l.ArtigoId == artigoId))
        {
            return true;
        }

        return await TemLotesAsync(artigoId);
    }

    public async Task<bool> TemLotesAsync(long artigoId)
    {
        return await _context.Lotes.AnyAsync(lote => lote.ArtigoId == artigoId);
    }

    public Task<Artigo?> ObterComBloqueioAsync(long id)
    {
        if (_context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O bloqueio exige uma transação ativa.");

        return _context.Artigos.FromSqlInterpolated(
                $"SELECT * FROM public.artigo WHERE id = {id} FOR UPDATE")
            .AsNoTracking().SingleOrDefaultAsync();
    }
}
