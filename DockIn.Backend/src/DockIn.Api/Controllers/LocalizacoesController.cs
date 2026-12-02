using System.Globalization;
using DockIn.Api.Contratos.Localizacoes;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Localizacao;
using DockIn.Application.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy = "ConsultarLocalizacoes")]
[Route("localizacoes")]
[Produces("application/json")]
public class LocalizacoesController(LocalizacaoService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(Pagina<LocalizacaoDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Pagina<LocalizacaoDTO>>> Listar(
        [FromQuery] ListarLocalizacoesRequest pedido)
    {
        var filtro = pedido.ParaFiltro();
        var (itens, total) = await service.ListarAsync(filtro);

        return Ok(new Pagina<LocalizacaoDTO>(itens, filtro.NumeroPagina, filtro.TamanhoPagina,
            total));
    }

    // Rota absoluta: fica neste controller para herdar a política ConsultarLocalizacoes (Gestor e Admin na Web).
    // No ArmazensController a política de classe (só Administrador) somar-se-ia e recusaria o Gestor.
    [HttpGet("/armazens/{armazemId}/localizacoes")]
    [ProducesResponseType(typeof(Pagina<LocalizacaoDTO>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Pagina<LocalizacaoDTO>>> ListarPorArmazem(
        [FromRoute] long armazemId,
        [FromQuery] ListarLocalizacoesArmazemRequest pedido)
    {
        var (itens, total) = await service.ListarPorArmazemAsync(
            armazemId, pedido.NumeroPagina, pedido.TamanhoPagina, pedido.Ativa);

        return Ok(new Pagina<LocalizacaoDTO>(itens, pedido.NumeroPagina, pedido.TamanhoPagina, total));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Obter([FromRoute] long id)
    {
        return Ok(await service.ObterPorIdAsync(id));
    }

    [HttpPost]
    [Authorize(Policy = "Administrador")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status201Created)]
    public async Task<ActionResult<LocalizacaoDTO>> Criar([FromBody] CriarLocalizacaoRequest pedido)
    {
        var criada = await service.CriarAsync(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = criada.LocalizacaoId }, criada);
    }

    [Authorize(Policy = "Administrador")]
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Alterar(
        [FromRoute] long id,
        [FromBody] AlterarLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarAsync(id, pedido.ParaEntrada()));
    }

    [Authorize(Policy = "Administrador")]
    [HttpPut("{id}/estado")]
    [ProducesResponseType(typeof(LocalizacaoDTO), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoDTO>> Estado(
        [FromRoute] long id,
        [FromBody] AlterarEstadoLocalizacaoRequest pedido)
    {
        return Ok(await service.AlterarEstadoAsync(id, pedido.Ativa));
    }
}