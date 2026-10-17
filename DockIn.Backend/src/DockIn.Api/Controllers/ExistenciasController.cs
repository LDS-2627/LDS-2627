using DockIn.Api.Contracts;
using DockIn.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "GestorStock")]
[Route("localizacoes/{localizacaoId:long}")]
public class ExistenciasController(ConsultaExistenciasService service) : ControllerBase
{
    [HttpGet("stock")]
    public async Task<ActionResult<LocalizacaoStockResposta>> Consultar(long localizacaoId)
        => Ok((await service.ConsultarAsync(localizacaoId)).ToResposta());

    [HttpGet("adjacentes/stock")]
    public async Task<ActionResult<AdjacenciasStockResposta>> ConsultarAdjacentes(long localizacaoId)
        => Ok((await service.ConsultarAdjacentesAsync(localizacaoId)).ToResposta());
}
