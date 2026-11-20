using DockIn.Api.Contratos.Consultas;
using DockIn.Application.DTOs;
using DockIn.Application.Models.Consultas;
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
    [ProducesResponseType(typeof(Pagina<StockBaixoResultado>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Pagina<StockBaixoResultado>>> Consultar(
        [FromQuery] StockBaixoRequest pedido, CancellationToken cancellationToken)
    {
        return Ok(await service.ConsultarAsync(pedido.ParaEntrada(), cancellationToken));
    }
}
