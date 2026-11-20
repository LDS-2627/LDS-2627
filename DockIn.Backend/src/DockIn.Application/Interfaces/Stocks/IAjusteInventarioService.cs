using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IAjusteInventarioService
{
    Task<MovimentoStockDTO> RegistarAsync(RegistarAjusteDTO pedido);
}
