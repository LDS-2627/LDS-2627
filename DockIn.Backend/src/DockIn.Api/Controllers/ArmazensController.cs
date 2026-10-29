using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Armazem;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("armazens")]
[Authorize(Policy = "Administrador")]
[Authorize(Policy = "GestorStock")]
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
        typeof(Pagina<ArmazemDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<ArmazemDto>>> Listar(
        [FromQuery] FiltroArmazensDto filtro)
    {
        var resultado = await _armazemService.ListarAsync(filtro);

        return Ok(resultado);
    }

    [HttpPost]
    [ProducesResponseType(
        typeof(ArmazemDto),
        StatusCodes.Status201Created)]
    public async Task<ActionResult<ArmazemDto>> Criar(
        [FromBody] CriarArmazemDto dto)
    {
        var armazem = await _armazemService.CriarAsync(dto);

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
        typeof(ArmazemDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDto>> ObterPorId(
        [FromRoute] long id)
    {
        var armazem = await _armazemService.ObterPorIdAsync(id);

        return Ok(armazem);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(
        typeof(ArmazemDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDto>> Atualizar(
        [FromRoute] long id,
        [FromBody] AtualizarArmazemDto dto)
    {
        var armazem = await _armazemService.AtualizarAsync(id, dto);

        return Ok(armazem);
    }

    [HttpPut("{id}/estado")]
    [ProducesResponseType(
        typeof(ArmazemDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<ArmazemDto>> AlterarEstado(
        [FromRoute] long id,
        [FromBody] AlterarEstadoArmazemDto dto)
    {
        var armazem = await _armazemService.AlterarEstadoAsync(id, dto);

        return Ok(armazem);
    }
}