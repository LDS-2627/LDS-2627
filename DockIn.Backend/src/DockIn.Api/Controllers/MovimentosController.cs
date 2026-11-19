using DockIn.Api.Contratos.Movimentos;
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
    private readonly ISaidaStock _saidaService;

    public MovimentosController(IEntradaStockService entradaService, ISaidaStock saidaService)
    {
        _entradaService = entradaService;
        _saidaService = saidaService;
    }

    [HttpPost("entradas")]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoStockDTO>> RegistarEntrada([FromBody] RegistarEntradaStockRequest pedido)
    {
        var movimento = await _entradaService.RegistarAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = movimento.OperacaoStockId }, movimento);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<MovimentoStockDTO>> Obter([FromRoute] long id)
    {
        return Ok(await _entradaService.ObterAsync(id));
    }

    [HttpPost("saidas")]
    [ProducesResponseType(typeof(MovimentoStockDTO), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoStockDTO>> RegistarSaida([FromBody] RegistarSaidaRequest pedido)
    {
        var movimento = await _saidaService.RegistarSaidaAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = movimento.OperacaoStockId }, movimento);
    }
}
