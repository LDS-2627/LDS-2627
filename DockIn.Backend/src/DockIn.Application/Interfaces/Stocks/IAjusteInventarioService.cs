using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface IAjusteInventarioService
{
    Task<MovimentoStockDto> RegistarAsync(RegistarAjusteDto pedido, CancellationToken ct = default);
    Task<MovimentoStockDto> ObterAsync(long id, CancellationToken ct = default);
}
