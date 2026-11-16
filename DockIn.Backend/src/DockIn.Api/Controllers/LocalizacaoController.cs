using System.Globalization;
using DockIn.Api.Contratos.Localizacoes;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("localizacoes")]
[Produces("application/json")]
public class LocalizacaoController(LocalizacaoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Pagina<LocalizacaoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<LocalizacaoDto>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] long? armazemId = null,
        [FromQuery] bool? ativa = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina, armazemId, ativa);

        return Ok(new Pagina<LocalizacaoDto>(itens, numeroPagina, tamanhoPagina,
            total));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDto>> Obter([FromRoute] long id)
    {
        return Ok(await service.ObterPorIdAsync(id));
    }

    [HttpPost]
    [ProducesResponseType(typeof(LocalizacaoDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<LocalizacaoDto>> Criar([FromBody] CriarLocalizacaoRequest pedido)
    {
        var criada = await service.CriarAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = criada.LocalizacaoId }, criada);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDto>> Alterar(
        [FromRoute] long id,
        [FromBody] AlterarLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarAsync(id, pedido.ParaEntrada()));
    }

    [HttpPut("{id}/estado")]
    [ProducesResponseType(typeof(LocalizacaoDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDto>> Estado(
        [FromRoute] long id,
        [FromBody] AlterarEstadoLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarEstadoAsync(id, pedido.Ativa));
    }
}
