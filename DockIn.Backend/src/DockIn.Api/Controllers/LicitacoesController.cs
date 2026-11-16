using DockIn.Api.Contratos.Licitacoes;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("licitacoes")]
[Authorize("GestorWeb")]
[Produces("application/json")]
public sealed class LicitacoesController : ControllerBase
{
    private readonly ILicitacaoService _service;

    public LicitacoesController(ILicitacaoService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<LicitacaoDto>> CriarAsync(
        [FromBody] CriarLicitacaoRequest pedido)
    {
        var licitacao = await _service.CriarAsync(pedido.ParaEntrada());

        return StatusCode(
            StatusCodes.Status201Created,
            licitacao);
    }

    [HttpGet("historico")]
    public async Task<ActionResult<Pagina<LicitacaoPublica>>> HistoricoConsulta(
        [FromQuery] HistoricoLicitacoesRequest pedido)
    {
        return Ok(await _service.HistoricoConsultas(pedido.ParaFiltro()));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LicitacaoDto>> ObterAsync(long id)
    {
        return Ok(await _service.ObterAsync(id));
    }

    [HttpPost("{id}/encerramento")]
    public async Task<ActionResult<LicitacaoDto>> EncerrarAsync(
        long id,
        [FromBody] EncerrarLicitacaoRequest pedido)
    {
        return Ok(await _service.EncerrarAsync(id, pedido.ParaEntrada()));
    }
}