using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public class InventarioRepository : IInventarioRepository
{
    private readonly ApplicationDbContext _context;

    public InventarioRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<T> ExecutarEmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken ct = default)
    {
        await using var transacao = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            var resultado = await operacao();
            await transacao.CommitAsync(ct);
            return resultado;
        }
        catch
        {
            // O Dispose da transação faz rollback; uma reconsulta não deve reutilizar entidades alteradas.
            _context.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<StockLocalizacao?> ObterStockComBloqueioAsync(long localizacaoId, long loteId,
        CancellationToken ct = default)
    {
        if (_context.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O bloqueio de stock exige uma transação ativa.");

        var query = _context.StocksLocalizacao
            .Where(s => s.LocalizacaoId == localizacaoId && s.LoteId == loteId);

        // Um UPDATE sem mudança de valor adquire o bloqueio da linha até ao fim da transação.
        // É traduzido pelo EF: não incrementa a versão nem altera a quantidade ou o histórico.
        var linhas = await query.ExecuteUpdateAsync(
            setters => setters.SetProperty(s => s.Versao, s => s.Versao), ct);
        if (linhas == 0)
            return null;

        var stock = await query.SingleAsync(ct);
        // ExecuteUpdate não sincroniza o tracking; a versão deve ser a que está na linha bloqueada.
        await _context.Entry(stock).ReloadAsync(ct);
        return stock;
    }

    public Task<OperacaoStock?> ObterAjusteAsync(long id, long responsavelId, CancellationToken ct = default)
    {
        return _context.Set<OperacaoStock>().AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == id && m.UtilizadorId == responsavelId &&
                                       m.Tipo == TipoOperacaoStock.Ajuste, ct);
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
            stock = StockLocalizacao.CriarVazio(localizacao.Id, lote.Id);
            _context.StocksLocalizacao.Add(stock);
        }

        return stock;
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
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflitoException("O stock foi alterado. Volte a consultar e repita a operação.");
        }
    }
}
