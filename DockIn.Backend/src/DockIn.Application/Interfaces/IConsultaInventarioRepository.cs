using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaInventarioRepository
{
    Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarAsync(FiltroInventario filtro);
}
