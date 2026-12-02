using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IPesquisaInventario
{
    Task<DockIn.Application.DTOs.Pagina<ArtigoDTO>> PesquisarArtigosAsync(FiltroArtigosDTO filtro);
    Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarExistenciasAsync(PesquisaExistenciasDTO pedido);
}
