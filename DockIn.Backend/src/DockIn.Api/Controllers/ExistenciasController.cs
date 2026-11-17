using DockIn.Application.DTOs.Adjacencias;
using DockIn.Application.DTOs.Existencias;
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
    [ProducesResponseType(typeof(LocalizacaoExistenciasDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoExistenciasDTO>> Consultar([FromRoute] long localizacaoId)
    {
        return Ok(await service.ConsultarAsync(localizacaoId));
    }

    [HttpGet("adjacentes/stock")]
    [ProducesResponseType(typeof(AdjacenciasExistenciasDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdjacenciasExistenciasDTO>> ConsultarAdjacentes([FromRoute] long localizacaoId)
    {
        return Ok(await service.ConsultarAdjacentesAsync(localizacaoId));
    }
}
