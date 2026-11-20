using DockIn.Api.Contratos.Consultas;
using DockIn.Application.Models;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "GestorStock")]
[Route("alertas/validade")]
public sealed class ValidadesController(ConsultaValidadesService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PaginaValidades), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginaValidades>> Consultar(
        [FromQuery] ValidadesRequest pedido, CancellationToken cancellationToken)
    {
        return Ok(await service.ConsultarAsync(pedido.ParaEntrada()));
    }
}
