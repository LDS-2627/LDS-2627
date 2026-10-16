
using DockIn.Application.Abstractions;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Artigos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

/// <summary>
/// Disponibiliza os endpoints de gestão do catálogo de artigos
/// e consulta das unidades de medida.
/// </summary>
[ApiController]
[Route("catalogo")]
[Authorize(Policy = "AdministradorWeb")]
[Produces("application/json")]
public sealed class ArtigosController : ControllerBase
{
    private readonly IArtigoService _artigoService;

    public ArtigosController(IArtigoService artigoService)
    {
        _artigoService = artigoService;
    }

    /// <summary>
    /// Lista as unidades de medida suportadas.
    /// </summary>
    [HttpGet("unidades")]
    [ProducesResponseType(
        typeof(PaginaDto<UnidadeMedidaDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaDto<UnidadeMedidaDto>>>
        ListarUnidadesAsync()
    {
        var resultado = await _artigoService.ListarUnidadesAsync();

        return Ok(resultado);
    }

    /// <summary>
    /// Lista artigos com filtros e paginação.
    /// </summary>
    [HttpGet("artigos")]
    [ProducesResponseType(
        typeof(PaginaDto<ArtigoDto>),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaDto<ArtigoDto>>> ListarAsync(
        [FromQuery] FiltroArtigosDto filtro)
    {
        var resultado = await _artigoService.ListarAsync(filtro);

        return Ok(resultado);
    }

    /// <summary>
    /// Obtém um artigo pelo identificador.
    /// </summary>
    [HttpGet("artigos/{id:long}")]
    [ProducesResponseType(
        typeof(ArtigoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArtigoDto>> ObterPorIdAsync(
        [FromRoute] long id)
    {
        var artigo = await _artigoService.ObterPorIdAsync(id);

        return Ok(artigo);
    }

    /// <summary>
    /// Cria um artigo.
    /// </summary>
    [HttpPost("artigos")]
    [ProducesResponseType(
        typeof(ArtigoDto),
        StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ArtigoDto>> CriarAsync(
        [FromBody] CriarArtigoDto dto)
    {
        var artigo = await _artigoService.CriarAsync(dto);

        return CreatedAtAction(
            nameof(ObterPorIdAsync),
            new { id = artigo.Id },
            artigo);
    }

    /// <summary>
    /// Atualiza os dados de um artigo.
    /// </summary>
    [HttpPut("artigos/{id:long}")]
    [ProducesResponseType(
        typeof(ArtigoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArtigoDto>> AtualizarAsync(
        [FromRoute] long id,
        [FromBody] AtualizarArtigoDto dto)
    {
        var artigo = await _artigoService.AtualizarAsync(id, dto);

        return Ok(artigo);
    }

    /// <summary>
    /// Ativa ou desativa um artigo.
    /// </summary>
    [HttpPut("artigos/{id:long}/estado")]
    [ProducesResponseType(
        typeof(ArtigoDto),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArtigoDto>> AlterarEstadoAsync(
        [FromRoute] long id,
        [FromBody] AlterarEstadoArtigoDto dto)
    {
        var artigo = await _artigoService.AlterarEstadoAsync(id, dto);

        return Ok(artigo);
    }
}
