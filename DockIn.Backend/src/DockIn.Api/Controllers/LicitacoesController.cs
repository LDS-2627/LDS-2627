using System.Globalization;
using System.Security.Claims;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Route("licitacoes")]
[Authorize("GestorWeb")]
[Produces("application/json")]
public sealed class LicitacoesController : ControllerBase
{
    private readonly ILicitacaoService _service;

    public LicitacoesController(ILicitacaoService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<LicitacaoDto>> CriarAsync(
        [FromBody] CriarLicitacaoDto pedido)
    {
        string? identificador = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!long.TryParse(
                identificador,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out long criadaPorId) ||
            criadaPorId <= 0)
        {
            throw new UnauthorizedAccessException(
                "Não foi possível identificar o utilizador autenticado.");
        }

        var licitacao = await _service.CriarAsync(
            pedido,
            criadaPorId);

        return StatusCode(
            StatusCodes.Status201Created,
            licitacao);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LicitacaoDto>> ObterAsync(long id)
    {
        return Ok(await _service.ObterAsync(id));
    }

    [HttpPost("{id}/encerramento")]
    public async Task<ActionResult<LicitacaoDto>> EncerrarAsync(
        long id,
        [FromBody] EncerrarLicitacaoDto pedido)
    {
        return Ok(await _service.EncerrarAsync(id, pedido));
    }
}
