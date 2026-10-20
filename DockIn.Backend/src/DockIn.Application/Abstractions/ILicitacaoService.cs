using DockIn.Application.Dtos.Licitacoes;

namespace DockIn.Application.Abstractions;

public interface ILicitacaoService
{
    Task<LicitacaoDto> CriarAsync(
        CriarLicitacaoDto pedido,
        long criadaPorId);
}