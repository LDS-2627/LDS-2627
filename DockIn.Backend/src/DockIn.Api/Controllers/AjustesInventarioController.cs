using DockIn.Api.Contracts;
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
    [ProducesResponseType(typeof(MovimentoResposta), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MovimentoResposta>> Registar(
        [FromBody] RegistarAjustePedido pedido, CancellationToken ct)
    {
        var movimento = await service.RegistarAsync(pedido.ToDto(), ct);
        return CreatedAtAction(nameof(Obter), new { id = movimento.OperacaoStockId }, movimento.ToResposta());
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MovimentoResposta), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MovimentoResposta>> Obter(string id, CancellationToken ct)
    {
        return Ok((await service.ObterAsync(Contratos.Id(id), ct)).ToResposta());
    }
}
