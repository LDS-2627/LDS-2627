using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "OperadorMobile")]
[Route("movimentos")]
public sealed class EntradasStockController(IEntradaStockService service) : ControllerBase
{
    [HttpPost("entradas")]
    public async Task<ActionResult<MovimentoStockDTO>> Registar(RegistarEntradaStockDTO pedido, CancellationToken ct)
    {
        var movimento = await service.RegistarAsync(pedido, ct);
        return CreatedAtAction(nameof(Obter), new { id = movimento.Id }, movimento);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<MovimentoStockDTO>> Obter(string id, CancellationToken ct) =>
        Ok(await service.ObterAsync(id, ct));
}
