using DockIn.Api.Contratos.Licitacoes;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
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
    public async Task<ActionResult<LicitacaoDTO>> CriarAsync(
        [FromBody] CriarLicitacaoRequest pedido)
    {
        var licitacao = await _service.CriarAsync(pedido.ParaEntrada());

        return StatusCode(
            StatusCodes.Status201Created,
            licitacao);
    }

    // A rota literal "abertas" tem precedência sobre "{id}", por isso GET /licitacoes/{id} não muda.
    [HttpGet("abertas")]
    public async Task<ActionResult<Pagina<LicitacaoDTO>>> ConsultarAbertasAsync(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(await _service.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina));
    }

    [HttpGet("historico")]
    public async Task<ActionResult<Pagina<LicitacaoPublica>>> HistoricoConsulta(
        [FromQuery] HistoricoLicitacoesRequest pedido)
    {
        return Ok(await _service.ConsultarHistoricoAsync(pedido.ParaFiltro()));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LicitacaoDTO>> ObterAsync(long id)
    {
        return Ok(await _service.ObterAsync(id));
    }

    [HttpPost("{id}/encerramento")]
    public async Task<ActionResult<LicitacaoDTO>> EncerrarAsync(
        long id,
        [FromBody] EncerrarLicitacaoRequest pedido)
    {
        return Ok(await _service.EncerrarAsync(id, pedido.ParaEntrada()));
    }
}