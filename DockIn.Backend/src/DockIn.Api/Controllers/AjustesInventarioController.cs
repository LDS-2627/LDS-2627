using DockIn.Api.Contratos.Movimentos;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "OperadorMobile")]
[Route("movimentos/ajustes")]
public sealed class AjustesInventarioController(IAjusteInventarioService service) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MovimentoStockDTO>> Registar([FromBody] RegistarAjusteRequest pedido)
    {
        var movimento = await service.RegistarAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(MovimentosController.Obter), "Movimentos",
            new { id = movimento.OperacaoStockId }, movimento);
    }
}
