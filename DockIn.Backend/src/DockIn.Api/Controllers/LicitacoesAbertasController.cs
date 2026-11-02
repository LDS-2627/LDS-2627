using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("licitacoes-abertas")]
[Produces("application/json")]
[Authorize(Policy = "ConsultarLicitacoesAbertas")]
public sealed class LicitacoesAbertasController(ILicitacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaDto<LicitacaoPublica>>> ConsultarAbertasAsync(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(await service.ConsultarAbertasAsync(numeroPagina, tamanhoPagina));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LicitacaoPublica>> ObterAbertaAsync(long id)
    {
        return Ok(await service.ObterAbertaAsync(id));
    }
}
