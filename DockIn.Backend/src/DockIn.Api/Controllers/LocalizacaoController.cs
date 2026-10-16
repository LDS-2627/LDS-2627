using System.Globalization;
using DockIn.Api.Contracts.I022;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DockIn.Api.Controllers;

[ApiController, Authorize(Policy = "AdministradorWeb"), Route("localizacoes")]
public class LocalizacaoController(LocalizacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaResposta<LocalizacaoResposta>>> Listar(
        int numeroPagina = 1, int tamanhoPagina = 30, string? armazemId = null, bool? ativa = null)
    {
        var (itens, total) = await service.ListarContratoAsync(numeroPagina, tamanhoPagina,
            armazemId is null ? null : ContratoI022.Id(armazemId), ativa);
        return Ok(new PaginaResposta<LocalizacaoResposta>(itens.Select(l => l.Resposta()).ToArray(),
            numeroPagina, tamanhoPagina, total.ToString(CultureInfo.InvariantCulture)));
    }
    [HttpGet("{id}")]
    public async Task<ActionResult<LocalizacaoResposta>> Obter(string id)
        => Ok((await service.ObterPorIdAsync(ContratoI022.Id(id))).Resposta());
    [HttpPost]
    public async Task<ActionResult<LocalizacaoResposta>> Criar(CriarLocalizacaoPedido pedido)
    {
        var criada = (await service.CriarAsync(new(ContratoI022.Id(pedido.ArmazemId), pedido.Codigo, pedido.Tipo))).Resposta();
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }
    [HttpPut("{id}")]
    public async Task<ActionResult<LocalizacaoResposta>> Alterar(string id, AlterarLocalizacaoPedido pedido)
    {
        var local = await service.ObterPorIdAsync(ContratoI022.Id(id));
        return Ok((await service.AlterarAsync(local.ArmazemId, local.LocalizacaoId, new(pedido.Codigo, pedido.Tipo))).Resposta());
    }
    [HttpPut("{id}/estado")]
    public async Task<ActionResult<LocalizacaoResposta>> Estado(string id, EstadoLocalizacaoPedido pedido)
    {
        if (pedido.Ativa is null) throw new ArgumentException("O campo ativa é obrigatório.");
        var local = await service.ObterPorIdAsync(ContratoI022.Id(id));
        return Ok((await service.AlterarEstadoAsync(local.ArmazemId, local.LocalizacaoId, pedido.Ativa.Value)).Resposta());
    }
}
