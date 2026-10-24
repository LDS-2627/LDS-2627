using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "GestorStock")]
[Route("inventario")]
public class InventarioController : ControllerBase
{
    private readonly IAlocacaoStock _alocacaoStock;
    private readonly ISaidaStock _saidaStock;

    public InventarioController(IAlocacaoStock alocacaoStock, ISaidaStock saidaStock)
    {
        _alocacaoStock = alocacaoStock;
        _saidaStock = saidaStock;
    }

    [HttpPost("alocacoes")]
    public async Task<ActionResult<AlocacaoStockDto>> Alocar([FromBody] AlocarStockDto pedido)
    {
        return Ok(await _alocacaoStock.AlocarAsync(pedido));
    }

    [HttpPost("saida")]
    public async Task<ActionResult<MovimentoStockDto>> RetirarStock([FromBody] RegistarSaidaDto dto)
    {
        return Ok(await _saidaStock.RegistarSaidaAsync(dto));
    }
}