using DockIn.Api.Contracts;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "OperadorMobile")]
[Route("movimentos")]
public sealed class MovimentosController : ControllerBase
{
    private readonly IEntradaStockService _entradaService;
    private readonly ISaidaStock _saidaStock;

    public MovimentosController(IEntradaStockService entradaService, ISaidaStock saidaStock)
    {
        _entradaService = entradaService;
        _saidaStock = saidaStock;
    }

    [HttpPost("entradas")]
    public async Task<ActionResult<MovimentoResposta>> RegistarEntrada([FromBody] RegistarEntradaStockDto pedido)
    {
        var movimento = await _entradaService.RegistarAsync(pedido);
        return CreatedAtAction(nameof(Obter), new
        {
            id = movimento.OperacaoStockId
        }, movimento.ToResposta());
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(MovimentoResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<MovimentoResposta>> Obter([FromRoute] long id)
    {
        return Ok((await _entradaService.ObterAsync(id)).ToResposta());
    }

    [HttpPost("saidas")]
    [ProducesResponseType(typeof(MovimentoResposta), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoResposta>> RegistarSaida([FromBody] RegistarSaidaDto pedido)
    {
        var movimento = await _saidaStock.RegistarSaidaAsync(pedido);
        return CreatedAtAction(nameof(Obter), new
        {
            id = movimento.OperacaoStockId
        }, movimento.ToResposta());
    }
}