using System.Globalization;
using DockIn.Api.Contracts;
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
    [ProducesResponseType(typeof(PaginaResposta<LocalizacaoResposta>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaResposta<LocalizacaoResposta>>> Listar(
        [FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30,
        [FromQuery] string? armazemId = null,
        [FromQuery] bool? ativa = null)
    {
        var (itens, total) = await service.ListarAsync(numeroPagina, tamanhoPagina,
            armazemId is null ? null : Contratos.Id(armazemId), ativa);

        return Ok(new PaginaResposta<LocalizacaoResposta>(itens.Select(l => l.Resposta()).ToArray(),
            numeroPagina, tamanhoPagina, total.ToString(CultureInfo.InvariantCulture)));
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(LocalizacaoResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoResposta>> Obter([FromRoute] string id)
    {
        var localizacao = await service.ObterPorIdAsync(Contratos.Id(id));

        return Ok(localizacao.Resposta());
    }

    [HttpPost]
    [ProducesResponseType(typeof(LocalizacaoResposta), StatusCodes.Status201Created)]
    public async Task<ActionResult<LocalizacaoResposta>> Criar([FromBody] CriarLocalizacaoPedido pedido)
    {
        var criada = await service.CriarAsync(new(
            Contratos.Id(pedido.ArmazemId),
            pedido.Codigo,
            pedido.Tipo));
        var resposta = criada.Resposta();
        return CreatedAtAction(nameof(Obter), new
        {
            id = resposta.Id
        }, resposta);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(LocalizacaoResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoResposta>> Alterar(
        [FromRoute] string id,
        [FromBody] AlterarLocalizacaoPedido pedido)
    {
        var alterada = await service.AlterarAsync(Contratos.Id(id), new(pedido.Codigo, pedido.Tipo));

        return Ok(alterada.Resposta());
    }

    [HttpPut("{id}/estado")]
    [ProducesResponseType(typeof(LocalizacaoResposta), StatusCodes.Status200OK)]
    public async Task<ActionResult<LocalizacaoResposta>> Estado(
        [FromRoute] string id,
        [FromBody] EstadoLocalizacaoPedido pedido)
    {
        if (pedido.Ativa is null)
        {
            throw new ArgumentException("O campo ativa é obrigatório.");
        }

        var alterada = await service.AlterarEstadoAsync(Contratos.Id(id), pedido.Ativa.Value);

        return Ok(alterada.Resposta());
    }
}
