using DockIn.Api.Contratos.Artigos;
using DockIn.Api.Contratos.Consultas;
using DockIn.Api.Contratos.Movimentos;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Artigos;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Models.Consultas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize]
[Route("inventario")]
public sealed class InventarioController(IPesquisaInventario consulta, IAlocacaoStock alocacao) : ControllerBase
{
    [HttpGet("artigos")]
    [ProducesResponseType(typeof(DockIn.Application.DTOs.Pagina<ArtigoDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<DockIn.Application.DTOs.Pagina<ArtigoDTO>>> PesquisarArtigos(
        [FromQuery] ListarArtigosRequest pedido)
        => Ok(await consulta.PesquisarArtigosAsync(pedido.ParaFiltro()));

    [HttpGet("existencias")]
    [HttpGet("stock")]
    [ProducesResponseType(typeof(PaginaPesquisa<PesquisaExistenciaResultado>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaPesquisa<PesquisaExistenciaResultado>>> ConsultarExistencias(
        [FromQuery] PesquisaExistenciasRequest pedido)
        => Ok(await consulta.ConsultarExistenciasAsync(pedido.ParaEntrada()));

    [HttpPost("alocacoes")]
    [Authorize(Policy = "GestorStock")]
    public async Task<ActionResult<AlocacaoStockDTO>> Alocar([FromBody] AlocarStockRequest pedido)
        => Ok(await alocacao.AlocarAsync(pedido.ParaEntrada()));
}
