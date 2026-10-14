using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy="AdministradorWeb")]
[Route("api/armazens/{armazemId:long}/ligacoes")]
public class LigacaoController(LigacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LigacaoDto>>> Listar(long armazemId)
        => Ok(await service.ListarAsync(armazemId));

    [HttpPost]
    public async Task<ActionResult<LigacaoDto>> Criar(long armazemId,CriarLigacaoDto dto)
    {
        if (dto.ArmazemId != armazemId) throw new LigacaoInvalidaException("O armazém do pedido difere da rota.");
        var criada = await service.CriarAsync(dto);
        return CreatedAtAction(nameof(Listar),new { armazemId },criada);
    }

    [HttpDelete("{origemId:long}/{destinoId:long}")]
    public async Task<IActionResult> Remover(long armazemId,long origemId,long destinoId)
    {
        await service.RemoverAsync(armazemId,origemId,destinoId);
        return NoContent();
    }

    [HttpGet("/api/armazens/{armazemId:long}/localizacoes/{id:long}/adjacentes")]
    public async Task<ActionResult<IEnumerable<LocalizacaoDto>>> Adjacentes(long armazemId,long id)
        => Ok(await service.ObterAdjacentesAsync(armazemId,id));
}