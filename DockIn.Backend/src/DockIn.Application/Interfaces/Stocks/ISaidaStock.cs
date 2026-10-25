using DockIn.Application.DTOs;

namespace DockIn.Application.Interfaces.Stocks;

public interface ISaidaStock
{
    Task<MovimentoStockDto> RegistarSaidaAsync(RegistarSaidaDto dto);
}
