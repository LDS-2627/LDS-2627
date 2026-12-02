using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IEntradaStockService
{
    Task<MovimentoStockDTO> RegistarAsync(RegistarEntradaStockDTO pedido);
    Task<MovimentoStockDTO> ObterAsync(long id);
}