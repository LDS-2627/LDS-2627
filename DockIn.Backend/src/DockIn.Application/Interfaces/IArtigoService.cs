using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;

namespace DockIn.Application.Interfaces;

public interface IArtigoService
{
    Task<ArtigoDTO> CriarAsync(CriarArtigoDTO dto);

    Task<ArtigoDTO> ObterPorIdAsync(long id);

    Task<Pagina<ArtigoDTO>> ListarAsync(FiltroArtigosDTO filtro);

    Task<ArtigoDTO> AtualizarAsync(long id, AtualizarArtigoDTO dto);

    Task<ArtigoDTO> AlterarEstadoAsync(
        long id,
        AlterarEstadoArtigoDTO dto);

    Task<Pagina<UnidadeMedidaDTO>> ListarUnidadesAsync();
}