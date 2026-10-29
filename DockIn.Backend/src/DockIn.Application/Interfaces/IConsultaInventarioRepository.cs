using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaInventarioRepository
{
    Task<Pagina<ExistenciaResultado>> ConsultarAsync(FiltroInventario filtro);
}
