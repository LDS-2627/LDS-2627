using System.Globalization;
using DockIn.Api.Contracts.I022;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DockIn.Api.Controllers;

[ApiController, Authorize(Policy = "AdministradorWeb"), Route("ligacoes")]
public class LigacaoController(LigacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaResposta<LigacaoResposta>>> Listar(
        int numeroPagina = 1, int tamanhoPagina = 30, string? armazemId = null)
    {
        var (itens, total) = await service.ListarContratoAsync(numeroPagina, tamanhoPagina,
            armazemId is null ? null : ContratoI022.Id(armazemId));
        return Ok(new PaginaResposta<LigacaoResposta>(itens.Select(l => l.Resposta()).ToArray(),
            numeroPagina, tamanhoPagina, total.ToString(CultureInfo.InvariantCulture)));
    }
    [HttpPut("{localizacaoAId}/{localizacaoBId}")]
    public async Task<ActionResult<LigacaoResposta>> Assegurar(string localizacaoAId, string localizacaoBId)
        => Ok((await service.AssegurarAsync(ContratoI022.Id(localizacaoAId), ContratoI022.Id(localizacaoBId))).Resposta());
    [HttpDelete("{localizacaoAId}/{localizacaoBId}")]
    public async Task<IActionResult> Remover(string localizacaoAId, string localizacaoBId)
    {
        await service.RemoverContratoAsync(ContratoI022.Id(localizacaoAId), ContratoI022.Id(localizacaoBId));
        return NoContent();
    }
}
