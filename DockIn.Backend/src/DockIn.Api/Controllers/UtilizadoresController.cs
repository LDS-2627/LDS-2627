using DockIn.Api.Contratos.Utilizadores;
using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController, Route("utilizadores"), Authorize(Policy = "Administrador")]
public class UtilizadoresController(IUtilizadorService service)
    : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginaUtilizadorDTO>> Listar([FromQuery] int numeroPagina = 1,
        [FromQuery] int tamanhoPagina = 30, [FromQuery] string? pesquisa = null, [FromQuery] bool? ativo = null)
    {
        return Ok(await service.ListarUtilizadores(numeroPagina, tamanhoPagina, pesquisa, ativo));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Obter(long id)
    {
        return Ok(await service.ObterUtilizador(id));
    }

    [HttpPost]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Criar([FromBody] CriarUtilizadorRequest pedido)
    {
        var user = await service.CriarUtilizador(pedido.ParaEntrada());
        return CreatedAtAction(nameof(Obter), new { id = user.Id }, user);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Editar(long id, [FromBody] EditarUtilizadorRequest pedido)
    {
        return Ok(await service.EditarUtilizador(id, pedido.ParaEntrada()));
    }

    [HttpPut("{id}/estado")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarEstado(long id,
        [FromBody] AlterarEstadoUtilizadorRequest pedido)
    {
        return Ok(await service.AlterarEstado(id, pedido.Ativo!.Value));
    }

    [HttpPut("{id}/perfil")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarPerfil(long id,
        [FromBody] AlterarPerfilUtilizadorRequest pedido)
    {
        return Ok(await service.AlterarPerfil(id, pedido.Perfil));
    }
}