using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Enums;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoService
{
    Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina = 1, int tamanhoPagina = 30);
    Task<LicitacaoPublica> ObterAbertaAsync(long id);

    Task<LicitacaoDto> CriarAsync(CriarLicitacaoDto pedido);

    Task<LicitacaoDto> EncerrarAsync(
        long licitacaoId,
        EncerrarLicitacaoDto pedido);

    Task<LicitacaoDto> ObterAsync(long licitacaoId);

    Task<Pagina<LicitacaoPublica>> HistoricoConsultas(FiltrarHistoricoConsultas filtro);
}