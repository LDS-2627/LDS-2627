using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

public interface IConsultaExistenciasRepository
{
    Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id);
    Task<IReadOnlyList<ExistenciaConsulta>> ObterExistenciasAsync(long localizacaoId);
    Task<IReadOnlyList<long>> ObterAdjacentesAsync(long localizacaoId, long armazemId);
}
