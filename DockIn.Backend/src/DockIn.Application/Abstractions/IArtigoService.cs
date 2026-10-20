using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;

namespace DockIn.Application.Abstractions;

public interface IArtigoService
{
    Task<ArtigoDto> CriarAsync(CriarArtigoDto dto);

    Task<ArtigoDto> ObterPorIdAsync(long id);

    Task<PaginaDto<ArtigoDto>> ListarAsync(FiltroArtigosDto filtro);

    Task<ArtigoDto> AtualizarAsync(long id, AtualizarArtigoDto dto);

    Task<ArtigoDto> AlterarEstadoAsync(
        long id,
        AlterarEstadoArtigoDto dto);

    Task<PaginaDto<UnidadeMedidaDto>> ListarUnidadesAsync();
}