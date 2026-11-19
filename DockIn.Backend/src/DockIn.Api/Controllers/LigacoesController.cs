using System.Globalization;
using DockIn.Api.Contratos.Ligacoes;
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
        [FromQuery] ListarLigacoesRequest pedido)
    {
        var filtro = pedido.ParaFiltro();
        var (itens, total) = await service.ListarAsync(filtro);

        return Ok(new Pagina<LigacaoDTO>(itens, filtro.NumeroPagina, filtro.TamanhoPagina,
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
