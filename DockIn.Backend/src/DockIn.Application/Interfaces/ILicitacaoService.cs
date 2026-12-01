using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Domain.Enums;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoService
{
    Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina = 1, int tamanhoPagina = 30);
    Task<LicitacaoPublica> ObterAbertaAsync(long id);

    Task<Pagina<LicitacaoDTO>> ConsultarAbertasGestorAsync(int numeroPagina = 1, int tamanhoPagina = 30);

    Task<LicitacaoDTO> CriarAsync(CriarLicitacaoDTO pedido);

    Task<LicitacaoDTO> EncerrarAsync(
        long licitacaoId,
        EncerrarLicitacaoDTO pedido);

    Task<LicitacaoDTO> ObterAsync(long licitacaoId);

    Task<Pagina<LicitacaoPublica>> ConsultarHistoricoAsync(FiltrarHistoricoConsultas filtro);
}