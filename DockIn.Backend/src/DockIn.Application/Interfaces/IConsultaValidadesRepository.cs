using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaValidadesRepository
{
    Task<PaginaValidades> ConsultarAsync(
        PoliticaValidade politica,
        FiltroInventario filtro,
        CancellationToken cancellationToken = default);
}
