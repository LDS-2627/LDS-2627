using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces.Stocks;

// Projeções de leitura: não duplicam nem pressupõem as entidades CLR da I022/I023.
public sealed record ArtigoParaEntrada(long Id, string Unidade, bool Ativo, bool? ExigeValidade);
public sealed record DestinoParaEntrada(long ArmazemId, bool LocalizacaoAtiva, bool ArmazemAtivo);

public interface IEntradaStockRepository
{
    Task<ITransacaoEntradaStock> IniciarAsync(CancellationToken ct);
    Task<MovimentoEntrada?> ObterMovimentoAsync(long id, long responsavelId, CancellationToken ct);
}

// Todas as leituras e escritas de uma entrada pertencem à mesma transação.
public interface ITransacaoEntradaStock : IAsyncDisposable
{
    Task<ArtigoParaEntrada?> ObterArtigoAsync(long id, CancellationToken ct);
    Task<DestinoParaEntrada?> ObterDestinoAsync(long id, CancellationToken ct);
    Task<LoteEntrada?> ObterLoteAsync(long id, CancellationToken ct);
    Task<bool> ExisteReferenciaAsync(long artigoId, string referencia, CancellationToken ct);
    Task<LoteEntrada> CriarLoteAsync(long artigoId, long armazemId, string referencia, DateOnly? validade, CancellationToken ct);
    Task<StockEntrada> ObterOuCriarStockAsync(long localizacaoId, long loteId, CancellationToken ct);
    Task<MovimentoEntrada> GuardarEntradaAsync(StockEntrada stock, decimal novaQuantidade,
        long responsavelId, DateTimeOffset data, CancellationToken ct);
    Task ConfirmarAsync(CancellationToken ct);
}
