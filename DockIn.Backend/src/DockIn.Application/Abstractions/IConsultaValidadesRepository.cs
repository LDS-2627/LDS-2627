using DockIn.Application.Models.Consultas;
using DockIn.Domain.Models;
namespace DockIn.Application.Abstractions;

public interface IConsultaValidadesRepository
{
    Task<PaginaValidades> ConsultarAsync(PoliticaValidade politica,
        FiltroInventario filtro, CancellationToken cancellationToken = default);
}
