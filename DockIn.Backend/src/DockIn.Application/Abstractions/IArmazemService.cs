using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Armazem;

namespace DockIn.Application.Abstractions;

public interface IArmazemService
{
    Task<ArmazemDto> CriarAsync(CriarArmazemDto dto);

    Task<ArmazemDto> ObterPorIdAsync(long id);

    Task<PaginaDto<ArmazemDto>> ListarAsync(
        FiltroArmazensDto filtro);

    Task<ArmazemDto> AtualizarAsync(
        long id,
        AtualizarArmazemDto dto);

    Task<ArmazemDto> AlterarEstadoAsync(
        long id,
        AlterarEstadoArmazemDto dto);
}