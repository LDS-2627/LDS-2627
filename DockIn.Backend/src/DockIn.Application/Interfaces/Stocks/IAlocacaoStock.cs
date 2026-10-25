using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IAlocacaoStock
{
    Task<AlocacaoStockDto> AlocarAsync(AlocarStockDto pedido);
}