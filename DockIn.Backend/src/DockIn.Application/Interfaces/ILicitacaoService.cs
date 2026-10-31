using DockIn.Application.Dtos.Licitacoes;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoService
{
    Task<LicitacaoDto> CriarAsync(
        CriarLicitacaoDto pedido,
        long criadaPorId);

    Task<LicitacaoDto> EncerrarAsync(
        long licitacaoId,
        EncerrarLicitacaoDto pedido);

    Task<LicitacaoDto> ObterAsync(long licitacaoId);
}
