using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("ligacoes")]
[Produces("application/json")]
public class LigacaoController(LigacaoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Pagina<LigacaoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<LigacaoDto>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] long? armazemId = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina, armazemId);

        return Ok(new Pagina<LigacaoDto>(itens, numeroPagina, tamanhoPagina,
            total.ToString(CultureInfo.InvariantCulture)));
    }

    [HttpPut("{localizacaoAId}/{localizacaoBId}")]
    [ProducesResponseType(typeof(LigacaoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LigacaoDto>> Assegurar(
        [FromRoute] long localizacaoAId,
        [FromRoute] long localizacaoBId)
    {
        return Ok(await service.AssegurarAsync(localizacaoAId, localizacaoBId));
    }

    [HttpDelete("{localizacaoAId}/{localizacaoBId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remover(
        [FromRoute] long localizacaoAId,
        [FromRoute] long localizacaoBId)
    {
        await service.RemoverAsync(localizacaoAId, localizacaoBId);
        return NoContent();
    }
}
