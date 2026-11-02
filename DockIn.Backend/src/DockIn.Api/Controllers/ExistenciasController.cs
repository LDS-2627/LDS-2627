using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "GestorStock")]
[Route("localizacoes/{localizacaoId:long}")]
public class ExistenciasController(ConsultaExistenciasService service) : ControllerBase
{
    [HttpGet("stock")]
    [ProducesResponseType(typeof(LocalizacaoExistenciasDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoExistenciasDto>> Consultar([FromRoute] long localizacaoId)
    {
        return Ok(await service.ConsultarAsync(localizacaoId));
    }

    [HttpGet("adjacentes/stock")]
    [ProducesResponseType(typeof(AdjacenciasExistenciasDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdjacenciasExistenciasDto>> ConsultarAdjacentes([FromRoute] long localizacaoId)
    {
        return Ok(await service.ConsultarAdjacentesAsync(localizacaoId));
    }
}
