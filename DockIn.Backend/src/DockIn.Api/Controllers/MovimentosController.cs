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
    [ProducesResponseType(typeof(MovimentoStockDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoStockDto>> Registar(
        [FromBody] RegistarEntradaStockDto pedido,
        CancellationToken ct)
    {
        var movimento = await _entradaService.RegistarAsync(pedido, ct);
        return CreatedAtAction(nameof(Obter), new
        {
            id = movimento.OperacaoStockId
        }, movimento);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MovimentoStockDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MovimentoStockDto>> Obter([FromRoute] string id, CancellationToken ct)
    {
        return Ok(await _entradaService.ObterAsync(id, ct));
    }

    [HttpPost("saidas")]
    [ProducesResponseType(typeof(MovimentoStockDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MovimentoStockDto>> RetirarStock([FromBody] RegistarSaidaDto dto)
    {
        var movimento = await _saidaStock.RegistarSaidaAsync(dto);
        return CreatedAtAction(nameof(Obter), new
        {
            id = movimento.OperacaoStockId
        }, movimento);
    }
}