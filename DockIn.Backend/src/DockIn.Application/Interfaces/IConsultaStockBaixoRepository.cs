using DockIn.Application.DTOs;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaStockBaixoRepository
{
    Task<Pagina<StockBaixoResultado>> ConsultarAsync(
        DateOnly dataReferencia, CriterioStockBaixo filtro,
        CancellationToken cancellationToken = default);
}
