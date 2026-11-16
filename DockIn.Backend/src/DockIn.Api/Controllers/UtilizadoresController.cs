using DockIn.Api.Contratos.Utilizadores;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController, Route("utilizadores"), Authorize(Policy = "Administrador")]
public class UtilizadoresController(IUtilizadorServico servico)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaUtilizadorDTO>> Listar([FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30, [FromQuery] string? pesquisa = null, [FromQuery] bool? ativo = null)
    {
        return Ok(await servico.ListarUtilizadores(numeroPagina, tamanhoPagina, pesquisa, ativo));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Obter(long id)
    {
        return Ok(await servico.ObterUtilizador(id));
    }

    [HttpPost]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Criar([FromBody] CriarUtilizadorRequest pedido)
    {
        var user = await servico.CriarUtilizador(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = user.Id }, user);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Editar(long id, [FromBody] EditarUtilizadorRequest pedido)
    {
        return Ok(await servico.EditarUtilizador(id, pedido.ParaEntrada()));
    }

    [HttpPut("{id}/estado")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarEstado(long id,
        [FromBody] AlterarEstadoUtilizadorRequest pedido)
    {
        return Ok(await servico.AlterarEstado(id, pedido.Ativo!.Value));
    }

    [HttpPut("{id}/perfil")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarPerfil(long id,
        [FromBody] AlterarPerfilUtilizadorRequest pedido)
    {
        return Ok(await servico.AlterarPerfil(id, pedido.Perfil));
    }
}