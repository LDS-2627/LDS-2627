using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoService
{
    Task<PaginaDto<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina = 1, int tamanhoPagina = 30);
    Task<LicitacaoPublica> ObterAbertaAsync(long id);

    Task<LicitacaoDto> CriarAsync(
        CriarLicitacaoDto pedido,
        long criadaPorId);

    Task<LicitacaoDto> EncerrarAsync(
        long licitacaoId,
        EncerrarLicitacaoDto pedido);

    Task<LicitacaoDto> ObterAsync(long licitacaoId);
}
