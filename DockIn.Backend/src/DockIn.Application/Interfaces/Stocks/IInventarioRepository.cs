using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces.Stocks;

public interface IInventarioRepository
{
    Task<T> ExecutarEmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken ct = default);

    Task<StockLocalizacao?> ObterStockComBloqueioAsync(long localizacaoId, long loteId,
        CancellationToken ct = default);

    Task<OperacaoStock?> ObterAjusteAsync(long id, long responsavelId, CancellationToken ct = default);

    Task<Lote?> ObterLoteAsync(long loteId);

    Task<Artigo?> ObterArtigoAsync(long artigoId);

    Task<Localizacao?> ObterLocalizacaoAsync(long localizacaoId);

    Task<Armazem?> ObterArmazemAsync(long armazemId);

    /// <summary>
    /// Devolve a existência do lote nessa localização, ou null se ainda não existir.
    /// </summary>
    Task<StockLocalizacao?> ObterStockAsync(Localizacao localizacao, Lote lote);

    /// <summary>
    /// Cria a existência com quantidade zero se ainda não existir; devolve a existência.
    /// </summary>
    Task<StockLocalizacao> GarantirStockComQuantidadeZeroAsync(Localizacao localizacao, Lote lote);

    void AdicionarMovimento(OperacaoStock movimento);
    /// <summary>
    /// Grava, num único commit, todas as alterações pendentes.
    /// </summary>
    Task GuardarAsync();
}
