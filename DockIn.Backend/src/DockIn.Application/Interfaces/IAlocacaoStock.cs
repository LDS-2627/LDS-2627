using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces;

public interface IAlocacaoStock
{
    Task<AlocacaoStockDto> AlocarAsync(AlocarStockDto pedido);
    }