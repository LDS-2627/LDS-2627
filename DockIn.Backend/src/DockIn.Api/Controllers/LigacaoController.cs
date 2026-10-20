using System.Globalization;
using DockIn.Api.Contracts;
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
    [ProducesResponseType(typeof(PaginaResposta<LigacaoResposta>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaResposta<LigacaoResposta>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] string? armazemId = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina,
            armazemId is null ? null : Contratos.Id(armazemId));

        return Ok(new PaginaResposta<LigacaoResposta>(itens.Select(l => l.Resposta()).ToArray(),
            numeroPagina, tamanhoPagina, total.ToString(CultureInfo.InvariantCulture)));
    }

    [HttpPut("{localizacaoAId}/{localizacaoBId}")]
    [ProducesResponseType(typeof(LigacaoResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<LigacaoResposta>> Assegurar(
        [FromRoute] string localizacaoAId,
        [FromRoute] string localizacaoBId)
    {
        var ligacao = await service.AssegurarAsync(
            Contratos.Id(localizacaoAId),
            Contratos.Id(localizacaoBId));

        return Ok(ligacao.Resposta());
    }

    [HttpDelete("{localizacaoAId}/{localizacaoBId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remover(
        [FromRoute] string localizacaoAId,
        [FromRoute] string localizacaoBId)
    {
        await service.RemoverAsync(Contratos.Id(localizacaoAId), Contratos.Id(localizacaoBId));
        return NoContent();
    }
}
