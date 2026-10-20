using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController, Route("utilizadores"), Authorize(Policy = "AdministradorWeb")]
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
    public async Task<ActionResult<UtilizadorRespostaDTO>> Criar(CriarUtilizadorDTO dto)
    {
        var user = await servico.CriarUtilizador(dto);
        return CreatedAtAction(nameof(Obter), new { id = user.Id }, user);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> Editar(long id, EditarUtilizadorDTO dto)
    {
        return Ok(await servico.EditarUtilizador(id, dto));
    }

    [HttpPut("{id}/estado")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarEstado(long id, AlterarEstadoDTO dto)
    {
        return Ok(await servico.AlterarEstado(id, dto.Ativo!.Value));
    }

    // Extensão da API v01 para satisfazer a alteração de perfil da I020.
    [HttpPut("{id}/perfil")]
    public async Task<ActionResult<UtilizadorRespostaDTO>> AlterarPerfil(long id, AlterarPerfilDTO dto)
    {
        return Ok(await servico.AlterarPerfil(id, dto.Perfil!.Value));
    }
}