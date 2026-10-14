using DockIn.Application.Dtos.Localizacao;
using DockIn.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DockIn.Api.Controllers;

[ApiController]
[Authorize(Policy="AdministradorWeb")]
[Route("api/armazens/{armazemId:long}/localizacoes")]
public class LocalizacaoController(LocalizacaoService service) : ControllerBase
{
    [HttpGet("/api/localizacoes")]
    public async Task<ActionResult<IEnumerable<LocalizacaoDto>>> Listar([FromQuery] int pagina=1,[FromQuery] int tamanho=5)
        => Ok(await service.ListarAsync(pagina,tamanho));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<LocalizacaoDto>> Obter(long armazemId,long id)
        => Ok(await service.ObterAsync(armazemId,id));

    [HttpPost]
    public async Task<ActionResult<LocalizacaoDto>> Criar(long armazemId,CriarLocalizacaoDto dto)
    {
        if (dto.ArmazemId != armazemId) throw new LocalizacaoInvalidaException("O armazém do pedido difere da rota.");
        var criada = await service.CriarAsync(dto);
        return CreatedAtAction(nameof(Obter),new { armazemId,id=criada.LocalizacaoId },criada);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<LocalizacaoDto>> Alterar(long armazemId,long id,AlterarLocalizacaoDto dto)
        => Ok(await service.AlterarAsync(armazemId,id,dto));

    [HttpPut("{id:long}/estado")]
    public async Task<ActionResult<LocalizacaoDto>> Estado(long armazemId,long id,EstadoLocalizacaoDto dto)
    {
        if (dto.Ativo is null) throw new LocalizacaoInvalidaException("O estado é obrigatório.");
        return Ok(await service.AlterarEstadoAsync(armazemId,id,dto.Ativo.Value));
    }
}
