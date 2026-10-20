using DockIn.Application.Dtos.Alertas;
using DockIn.Domain.Models;

namespace DockIn.Application.Abstractions;

public interface IConsultaValidadesRepository
{
    Task<PaginaValidadesDto> ConsultarAsync(PoliticaValidade politica,
        FiltroValidadesDto filtro, CancellationToken cancellationToken = default);
}
