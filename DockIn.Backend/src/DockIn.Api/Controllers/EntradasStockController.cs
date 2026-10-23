using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "OperadorMobile")]
[Route("movimentos")]
public sealed class EntradasStockController(IEntradaStockService service) : ControllerBase
{
    [HttpPost("entradas")]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoStockDTO>> Registar(
        [FromBody] RegistarEntradaStockDTO pedido,
        CancellationToken ct)
    {
        var movimento = await service.RegistarAsync(pedido, ct);
        return CreatedAtAction(nameof(Obter), new
        {
            id = movimento.Id
        }, movimento);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<MovimentoStockDTO>> Obter([FromRoute] string id, CancellationToken ct)
    {
        return Ok(await service.ObterAsync(id, ct));
    }
}
