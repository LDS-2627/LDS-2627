using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces.Stocks;

public interface IInventarioRepository
{
    Task<Lote?> ObterLoteAsync(long loteId);

    Task<Artigo?> ObterArtigoAsync(long artigoId);

    Task<Localizacao?> ObterLocalizacaoAsync(long localizacaoId);

    Task<Armazem?> ObterArmazemAsync(long armazemId);

    /// <summary>
    /// Devolve a existência do lote nessa localização, ou null se ainda não existir.
    /// </summary>
    Task<StockLocalizacao?> ObterStockAsync(Localizacao localizacao, Lote lote);

    /// <summary>Devolve a existência identificada, ou null se não existir.</summary>
    Task<StockLocalizacao?> ObterStockPorIdAsync(long stockLocalizacaoId);

    /// <summary>
    /// Cria a existência com quantidade zero se ainda não existir; devolve a existência.
    /// </summary>
    Task<StockLocalizacao> GarantirStockComQuantidadeZeroAsync(Localizacao localizacao, Lote lote);

    /// <summary>
    /// Devolve o movimento só se tiver sido registado por esse utilizador.
    /// </summary>
    Task<OperacaoStock?> ObterMovimentoAsync(long movimentoId, long utilizadorId);

    /// <summary>
    /// Regista um lote novo; fica gravado no próximo GuardarAsync, junto com a existência e o movimento.
    /// </summary>
    void AdicionarLote(Lote lote);

    void AdicionarMovimento(OperacaoStock movimento);

    /// <summary>
    /// Grava, num único commit, todas as alterações pendentes.
    /// </summary>
    Task GuardarAsync();
}