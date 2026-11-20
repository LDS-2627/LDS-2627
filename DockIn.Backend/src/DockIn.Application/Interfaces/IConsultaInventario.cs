using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Interfaces;

// Consultas só de leitura: devolvem projeções, nunca entidades para alterar.
public interface IConsultaInventario
{
    Task<IdentificacaoConsultaDTO?> ObterLocalizacaoAsync(long id);

    Task<IReadOnlyList<ExistenciaResultado>> ObterExistenciasAsync(long localizacaoId, DateOnly hoje);

    Task<IReadOnlyList<long>> ObterAdjacentesAsync(long localizacaoId, long armazemId);

    Task<PaginaValidades> ConsultarValidadesAsync(PoliticaValidade politica, FiltroInventario filtro);

    Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarAsync(FiltroInventario filtro);
}
