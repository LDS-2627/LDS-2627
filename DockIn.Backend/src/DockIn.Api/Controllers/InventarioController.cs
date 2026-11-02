using DockIn.Api.Contracts;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize]
[Route("inventario")]
public sealed class InventarioController(IPesquisaInventario consulta, IAlocacaoStock alocacao) : ControllerBase
{
    [HttpGet("artigos")]
    [Authorize(Policy = "PesquisaInventario")]
    [ProducesResponseType(typeof(DockIn.Application.Dtos.Pagina<ArtigoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<DockIn.Application.Dtos.Pagina<ArtigoDto>>> PesquisarArtigos([FromQuery] FiltroArtigosDto filtro)
        => Ok(await consulta.PesquisarArtigosAsync(filtro));

    [HttpGet("existencias")]
    [HttpGet("stock")]
    [Authorize(Policy = "PesquisaInventario")]
    [ProducesResponseType(typeof(PaginaResposta<InventarioExistenciaResposta>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaResposta<InventarioExistenciaResposta>>> ConsultarExistencias(
        [FromQuery] FiltroInventarioPedido filtro)
        => Ok((await consulta.ConsultarExistenciasAsync(filtro.ToDto())).ToResposta());

    [HttpPost("alocacoes")]
    [Authorize(Policy = "GestorStock")]
    public async Task<ActionResult<AlocacaoStockDto>> Alocar([FromBody] AlocarStockDto pedido)
        => Ok(await alocacao.AlocarAsync(pedido));
}
