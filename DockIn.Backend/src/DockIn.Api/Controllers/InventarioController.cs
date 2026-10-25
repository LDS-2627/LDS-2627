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

    public InventarioController(IAlocacaoStock alocacaoStock, ISaidaStock saidaStock)
    {
        _alocacaoStock = alocacaoStock;
    }

    [HttpPost("alocacoes")]
    public async Task<ActionResult<AlocacaoStockDto>> Alocar([FromBody] AlocarStockDto pedido)
    {
        return Ok(await _alocacaoStock.AlocarAsync(pedido));
    }
}