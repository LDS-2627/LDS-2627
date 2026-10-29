using System.Globalization;
using System.Security.Claims;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Mappers;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class PropostasController(SubmeterProposta submissao, ConsultaPropostas consulta) : ControllerBase
{
    [HttpPost("licitacoes/{id}/propostas")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PropostaDto>> SubmeterAsync(string id, [FromBody] SubmeterPropostaDto pedido)
    {
        var resultado = await submissao.ExecutarAsync(PropostaMapper.ParaPedido(Id(id), pedido), Identidade());
        var dto = PropostaMapper.ParaDto(resultado);
        return Created($"/minhas-propostas/{dto.Id}", dto);
    }

    [HttpGet("licitacoes/{id}/propostas")]
    [Authorize(Policy = "ConsultarPropostasRecebidas")]
    public async Task<ActionResult<PaginaDto<PropostaDto>>> RecebidasAsync(string id,
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(ParaDto(await consulta.ConsultarRecebidasAsync(Id(id), Identidade(), numeroPagina, tamanhoPagina)));
    }

    [HttpGet("minhas-propostas")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PaginaDto<PropostaDto>>> MinhasAsync(
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 30)
    {
        return Ok(ParaDto(await consulta.ConsultarMinhasAsync(Identidade(), numeroPagina, tamanhoPagina)));
    }

    [HttpGet("minhas-propostas/{id}")]
    [Authorize(Policy = "LicitadorWeb")]
    public async Task<ActionResult<PropostaDto>> MinhaAsync(string id)
    {
        var proposta = await consulta.ConsultarMinhaAsync(Id(id), Identidade())
                       ?? throw new NotFoundException("A proposta não existe.");
        return Ok(PropostaMapper.ParaDto(proposta));
    }

    private IdentidadeUtilizador Identidade()
    {
        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
                CultureInfo.InvariantCulture, out var id) || id <= 0 ||
            !Enum.TryParse<Perfil>(User.FindFirstValue(ClaimTypes.Role), out var perfil) ||
            !Enum.TryParse<Plataforma>(User.FindFirstValue("plataforma"), out var plataforma))
            throw new UnauthorizedAccessException("Não foi possível identificar a sessão.");
        return new IdentidadeUtilizador(id, perfil, plataforma);
    }

    private static long Id(string valor)
    {
        if (!long.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
            throw new ArgumentException("O identificador deve ser um inteiro positivo de 64 bits.");
        return id;
    }

    private static PaginaDto<PropostaDto> ParaDto(PaginaPropostas pagina) => new(
        pagina.Itens.Select(PropostaMapper.ParaDto), pagina.NumeroPagina, pagina.TamanhoPagina,
        pagina.Total.ToString(CultureInfo.InvariantCulture));
}