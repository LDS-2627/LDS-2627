using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Ligacao;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("ligacoes")]
[Produces("application/json")]
public class LigacoesController(LigacaoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Pagina<LigacaoDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<LigacaoDTO>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] long? armazemId = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina, armazemId);

        return Ok(new Pagina<LigacaoDTO>(itens, numeroPagina, tamanhoPagina,
            total));
    }

    [HttpPut("{localizacaoAId}/{localizacaoBId}")]
    [ProducesResponseType(typeof(LigacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LigacaoDTO>> Assegurar(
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
