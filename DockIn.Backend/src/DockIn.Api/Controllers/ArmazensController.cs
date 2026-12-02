using DockIn.Api.Contratos.Armazens;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Armazem;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("armazens")]
[Authorize(Policy = "Administrador")]
[Produces("application/json")]
public sealed class ArmazensController : ControllerBase
{
    private readonly IArmazemService _armazemService;

    public ArmazensController(IArmazemService armazemService)
    {
        _armazemService = armazemService;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(Pagina<ArmazemDTO>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<ArmazemDTO>>> Listar(
        [FromQuery] ListarArmazensRequest pedido)
    {
        var resultado = await _armazemService.ListarAsync(pedido.ParaFiltro());

        return Ok(resultado);
    }

    [HttpPost]
    [ProducesResponseType(
        typeof(ArmazemDTO),
        StatusCodes.Status201Created)]
    public async Task<ActionResult<ArmazemDTO>> Criar(
        [FromBody] CriarArmazemRequest pedido)
    {
        var armazem = await _armazemService.CriarAsync(pedido.ParaEntrada());

        return CreatedAtAction(
            nameof(ObterPorId),
            new
            {
                id = armazem.Id
            },
            armazem);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(
        typeof(ArmazemDTO),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDTO>> ObterPorId(
        [FromRoute] long id)
    {
        var armazem = await _armazemService.ObterPorIdAsync(id);

        return Ok(armazem);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(
        typeof(ArmazemDTO),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDTO>> Atualizar(
        [FromRoute] long id,
        [FromBody] AtualizarArmazemRequest pedido)
    {
        var armazem = await _armazemService.AtualizarAsync(id, pedido.ParaEntrada());

        return Ok(armazem);
    }

    [HttpPut("{id}/estado")]
    [ProducesResponseType(
        typeof(ArmazemDTO),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDTO>> AlterarEstado(
        [FromRoute] long id,
        [FromBody] AlterarEstadoArmazemRequest pedido)
    {
        var armazem = await _armazemService.AlterarEstadoAsync(id, pedido.ParaEntrada());

        return Ok(armazem);
    }
}