using DockIn.Application.Services;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Dtos.Adjacencias;
using Microsoft.AspNetCore.Mvc;
namespace DockIn.Api.Controllers;

[ApiController]
[Route("api/localizacoes/{localizacaoId:long}")]
public class ExistenciasController(ConsultaExistenciasService service) : ControllerBase
{
    [HttpGet("existencias")]
    public async Task<ActionResult<LocalizacaoExistenciasDto>> Consultar(long localizacaoId)
        => Ok(await service.ConsultarAsync(localizacaoId));

    [HttpGet("adjacentes/existencias")]
    public async Task<ActionResult<AdjacenciasExistenciasDto>> ConsultarAdjacentes(long localizacaoId)
        => Ok(await service.ConsultarAdjacentesAsync(localizacaoId));
}
