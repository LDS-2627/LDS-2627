using DockIn.Application.Dtos.Licitacoes;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoService
{
    Task<LicitacaoDto> CriarAsync(
        CriarLicitacaoDto pedido,
        long criadaPorId);
}