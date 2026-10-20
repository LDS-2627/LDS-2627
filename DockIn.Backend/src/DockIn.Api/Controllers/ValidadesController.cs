using DockIn.Api.Contracts;
using DockIn.Application.Dtos.Alertas;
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
    [ProducesResponseType(typeof(PaginaValidadesResposta), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginaValidadesResposta>> Consultar(
        [FromQuery] FiltroValidadesDto filtro, CancellationToken cancellationToken)
    {
        return Ok((await service.ConsultarAsync(filtro, cancellationToken)).ToResposta());
    }
}
