using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaInventario
{
    Task<PaginaDto<ArtigoDto>> PesquisarArtigosAsync(FiltroArtigosDto filtro);
    Task<Pagina<ExistenciaResultado>> ConsultarExistenciasAsync(FiltroInventario filtro);
}
