using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.DTOs;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IPesquisaInventario
{
    Task<DockIn.Application.Dtos.Pagina<ArtigoDto>> PesquisarArtigosAsync(FiltroArtigosDto filtro);
    Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarExistenciasAsync(PesquisaExistenciasDto pedido);
}
