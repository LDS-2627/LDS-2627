using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IAjusteInventarioService
{
    Task<MovimentoStockDto> RegistarAsync(RegistarAjusteDto pedido);
    Task<MovimentoStockDto> ObterAsync(long id);
}
