using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaStockBaixoRepository
{
    Task<PaginaDto<StockBaixoResultado>> ConsultarAsync(
        DateOnly dataReferencia, FiltroStockBaixoDto filtro,
        CancellationToken cancellationToken = default);
}
