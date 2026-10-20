using DockIn.Application.DTOs;
namespace DockIn.Application.Interfaces;

public interface IEntradaStockService
{
    Task<MovimentoStockDTO> RegistarAsync(RegistarEntradaStockDTO pedido, CancellationToken ct = default);
    Task<MovimentoStockDTO> ObterAsync(string id, CancellationToken ct = default);
}
public interface IOperadorEntradaAtual
{
    long ExigirOperadorMobile();
}
