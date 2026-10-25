using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IEntradaStockService
{
    Task<MovimentoStockDto> RegistarAsync(RegistarEntradaStockDto pedido, CancellationToken ct = default);
    Task<MovimentoStockDto> ObterAsync(string id, CancellationToken ct = default);
}
public interface IOperadorEntradaAtual
{
    long ExigirOperadorMobile();
}
