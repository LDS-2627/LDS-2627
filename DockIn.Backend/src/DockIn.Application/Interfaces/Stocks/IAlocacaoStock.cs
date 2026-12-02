using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;

namespace DockIn.Application.Interfaces.Stocks;

public interface IAlocacaoStock
{
    Task<AlocacaoStockDTO> AlocarAsync(AlocarStockDTO pedido);
}