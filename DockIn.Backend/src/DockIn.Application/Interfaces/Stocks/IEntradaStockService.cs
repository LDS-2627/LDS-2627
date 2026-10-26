using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IEntradaStockService
{
    Task<MovimentoStockDto> RegistarAsync(RegistarEntradaStockDto pedido);
    Task<MovimentoStockDto> ObterAsync(string id);
}