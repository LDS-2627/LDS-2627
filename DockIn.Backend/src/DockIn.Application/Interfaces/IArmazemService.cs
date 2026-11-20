using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Armazem;

namespace DockIn.Application.Interfaces;

public interface IArmazemService
{
    Task<ArmazemDTO> CriarAsync(CriarArmazemDTO dto);

    Task<ArmazemDTO> ObterPorIdAsync(long id);

    Task<Pagina<ArmazemDTO>> ListarAsync(
        FiltroArmazensDTO filtro);

    Task<ArmazemDTO> AtualizarAsync(
        long id,
        AtualizarArmazemDTO dto);

    Task<ArmazemDTO> AlterarEstadoAsync(
        long id,
        AlterarEstadoArmazemDTO dto);
}