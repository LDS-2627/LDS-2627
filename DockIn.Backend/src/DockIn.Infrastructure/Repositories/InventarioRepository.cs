using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DockIn.Infrastructure.Repositories;

public class InventarioRepository : IInventarioRepository
{
    private readonly ApplicationDbContext _context;

    public InventarioRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Lote?> ObterLoteAsync(long loteId)
    {
        return _context.Lotes.FirstOrDefaultAsync(l => l.Id == loteId);
    }

    public Task<Artigo?> ObterArtigoAsync(long artigoId)
    {
        return _context.Artigos.FirstOrDefaultAsync(a => a.Id == artigoId);
    }

    public Task<Localizacao?> ObterLocalizacaoAsync(long localizacaoId)
    {
        return _context.Localizacoes.FirstOrDefaultAsync(l => l.Id == localizacaoId);
    }

    public Task<Armazem?> ObterArmazemAsync(long armazemId)
    {
        return _context.Armazens.FirstOrDefaultAsync(a => a.Id == armazemId);
    }

    public Task<StockLocalizacao?> ObterStockAsync(Localizacao localizacao, Lote lote)
    {
        return _context.StocksLocalizacao.FirstOrDefaultAsync(s =>
            s.LocalizacaoId == localizacao.Id && s.LoteId == lote.Id);
    }

    public async Task<StockLocalizacao> GarantirStockComQuantidadeZeroAsync(Localizacao localizacao, Lote lote)
    {
        StockLocalizacao? stock = await ObterStockAsync(localizacao, lote);
        if (stock == null)
        {
            stock = StockLocalizacao.CriarVazio(localizacao, lote);
            _context.StocksLocalizacao.Add(stock);
        }

        return stock;
    }

    public Task<OperacaoStock?> ObterMovimentoAsync(long movimentoId, long utilizadorId)
    {
        return _context.Set<OperacaoStock>()
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == movimentoId && o.UtilizadorId == utilizadorId);
    }

    public void AdicionarLote(Lote lote)
    {
        _context.Lotes.Add(lote);
    }

    public void AdicionarMovimento(OperacaoStock movimento)
    {
        _context.Add(movimento);
    }

    public async Task GuardarAsync()
    {
        await using var transacao = await _context.Database.BeginTransactionAsync();
        try
        {
            // Só os lotes novos precisam de coordenar a criação com a edição do artigo.
            var novosLotes = _context.ChangeTracker.Entries<Lote>()
                .Where(e => e.State == EntityState.Added).Select(e => e.Entity)
                .OrderBy(l => l.ArtigoId).ToArray();
            foreach (var lote in novosLotes)
            {
                var artigo = await _context.Artigos.FromSqlInterpolated(
                        $"SELECT * FROM public.artigo WHERE id = {lote.ArtigoId} FOR UPDATE")
                    .AsNoTracking().SingleOrDefaultAsync()
                    ?? throw new NotFoundException("O artigo indicado não existe.");
                if (!artigo.Ativo || artigo.Unidade != lote.Artigo.Unidade ||
                    (artigo.RequerValidade && lote.Validade is null))
                    throw new ConflitoException("O artigo foi alterado. Volte a consultar e repita a entrada.");
            }

            await _context.SaveChangesAsync();
            await transacao.CommitAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new VersaoStockDivergenteException("O stock foi alterado. Volte a consultar e repita a operação.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        } postgres)
        {
            // Duas entradas em simultâneo podem criar o mesmo lote ou a mesma existência.
            string mensagem = postgres.ConstraintName == "ux_lote_artigo_referencia"
                ? "Referência já existente neste artigo; utilize loteId."
                : "O stock foi alterado. Volte a consultar e repita a operação.";

            throw new ConflitoException(mensagem, exception);
        }
    }
}
