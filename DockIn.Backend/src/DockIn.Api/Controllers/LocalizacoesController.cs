using System.Globalization;
using DockIn.Api.Contratos.Localizacoes;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Localizacao;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "Administrador")]
[Route("localizacoes")]
[Produces("application/json")]
public class LocalizacoesController(LocalizacaoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Pagina<LocalizacaoDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<LocalizacaoDTO>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] long? armazemId = null,
        [FromQuery] bool? ativa = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina, armazemId, ativa);

        return Ok(new Pagina<LocalizacaoDTO>(itens, numeroPagina, tamanhoPagina,
            total));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Obter([FromRoute] long id)
    {
        return Ok(await service.ObterPorIdAsync(id));
    }

    [HttpPost]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status201Created)]
    public async Task<ActionResult<LocalizacaoDTO>> Criar([FromBody] CriarLocalizacaoRequest pedido)
    {
        var criada = await service.CriarAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = criada.LocalizacaoId }, criada);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Alterar(
        [FromRoute] long id,
        [FromBody] AlterarLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarAsync(id, pedido.ParaEntrada()));
    }

    [HttpPut("{id}/estado")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Estado(
        [FromRoute] long id,
        [FromBody] AlterarEstadoLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarEstadoAsync(id, pedido.Ativa));
    }
}
