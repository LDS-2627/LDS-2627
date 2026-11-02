using DockIn.Api.Contracts;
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
    [ProducesResponseType(typeof(LocalizacaoStockResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoStockResposta>> Consultar([FromRoute] long localizacaoId)
    {
        return Ok((await service.ConsultarAsync(localizacaoId)).ToResposta());
    }

    [HttpGet("adjacentes/stock")]
    [ProducesResponseType(typeof(AdjacenciasStockResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdjacenciasStockResposta>> ConsultarAdjacentes([FromRoute] long localizacaoId)
    {
        return Ok((await service.ConsultarAdjacentesAsync(localizacaoId)).ToResposta());
    }
}
