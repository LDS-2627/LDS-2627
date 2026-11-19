using DockIn.Api.Contratos.Licitacoes;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Models;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class PropostasController(SubmeterProposta submissao, ConsultaPropostasService consulta) : ControllerBase
{
    [HttpGet("minhas-participacoes")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<Pagina<ParticipacaoLicitacaoResultado>>> ParticipacoesAsync(
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(await consulta.ConsultarParticipacoesAsync(numeroPagina, tamanhoPagina));
    }

    [HttpGet("minhas-participacoes/{id}")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<ParticipacaoLicitacaoResultado>> ParticipacaoAsync(long id)
    {
        return Ok(await consulta.ConsultarParticipacaoAsync(id)
                  ?? throw new NotFoundException("A participação não existe."));
    }

    [HttpPost("licitacoes/{id}/propostas")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PropostaResultado>> SubmeterAsync(long id, [FromBody] SubmeterPropostaRequest pedido)
    {
        var resultado = await submissao.ExecutarAsync(pedido.ParaEntrada(id));
        return Created($"/minhas-propostas/{resultado.Id}", resultado);
    }

    [HttpGet("licitacoes/{id}/propostas")]
    [Authorize(Policy = "GestorWeb")]
    public async Task<ActionResult<PaginaPropostas>> RecebidasAsync(long id,
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(await consulta.ConsultarRecebidasAsync(id, numeroPagina, tamanhoPagina));
    }

    [HttpGet("minhas-propostas")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PaginaPropostas>> MinhasAsync(
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(await consulta.ConsultarMinhasAsync(numeroPagina, tamanhoPagina));
    }

    [HttpGet("minhas-propostas/{id}")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PropostaResultado>> MinhaAsync(long id)
    {
        return Ok(await consulta.ConsultarMinhaAsync(id)
                  ?? throw new NotFoundException("A proposta não existe."));
    }
}
