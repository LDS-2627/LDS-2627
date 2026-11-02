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

    public Task<StockLocalizacao?> ObterStockPorIdAsync(long stockLocalizacaoId)
    {
        return _context.StocksLocalizacao.FirstOrDefaultAsync(s => s.Id == stockLocalizacaoId);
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
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConflitoException("O stock foi alterado. Volte a consultar e repita a operação.", exception);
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
