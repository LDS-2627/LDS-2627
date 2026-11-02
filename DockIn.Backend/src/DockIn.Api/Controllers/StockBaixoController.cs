using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Mappers;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "GestorStock")]
[Route("alertas/stock-baixo")]
public sealed class StockBaixoController(ConsultaStockBaixoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginaDto<StockBaixoResposta>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginaDto<StockBaixoResposta>>> Consultar(
        [FromQuery] FiltroStockBaixoDto filtro, CancellationToken cancellationToken)
    {
        return Ok((await service.ConsultarAsync(filtro, cancellationToken)).ToResposta());
    }
}
