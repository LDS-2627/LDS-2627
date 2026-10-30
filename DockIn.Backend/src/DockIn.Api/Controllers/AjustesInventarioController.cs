using DockIn.Api.Contracts;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "OperadorMobile")]
[Route("movimentos/ajustes")]
public sealed class AjustesInventarioController(
    IAjusteInventarioService service,
    IInventarioRepository repository) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(MovimentoResposta), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MovimentoResposta>> Registar(
        [FromBody] RegistarAjustePedido pedido)
    {
        var stockId = Contratos.Id(pedido.StockLocalizacaoId);
        // Validar o formato antes de consultar; o DTO interno mantém o modelo de classes v02.
        var dto = pedido.ToDto(0, 0);
        var stock = await repository.ObterStockPorIdAsync(stockId)
            ?? throw new KeyNotFoundException("Existência não encontrada.");
        var movimento = await service.RegistarAsync(dto with
        {
            LocalizacaoId = stock.LocalizacaoId,
            LoteId = stock.LoteId
        });
        return CreatedAtAction(nameof(MovimentosController.Obter), "Movimentos",
            new { id = movimento.OperacaoStockId }, movimento.ToResposta());
    }
}
