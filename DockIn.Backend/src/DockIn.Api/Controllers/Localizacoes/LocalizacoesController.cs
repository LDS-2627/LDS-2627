using DockIn.Application;
using DockIn.Api.Contracts.Localizacoes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DockIn.Api.Controllers;

[ApiController, Authorize(Policy = "AdministradorWeb"), Route("localizacoes")]
public sealed class LocalizacoesController(ILocalizacoesService service) : ControllerBase
{
    [HttpGet]
    public Task<Pagina<LocalizacaoDto>> Listar([FromQuery] long? armazemId, [FromQuery] bool? ativa,
        CancellationToken ct, [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 20)
        => service.Listar(armazemId, ativa, numeroPagina, tamanhoPagina, ct);
    [HttpGet("{id:long}")]
    public Task<LocalizacaoDto> Obter(long id, CancellationToken ct) => service.Obter(id, ct);
    [HttpPost]
    public async Task<ActionResult<LocalizacaoDto>> Criar(CriarLocalizacaoHttp p, CancellationToken ct)
    {
        var l = await service.Criar(new CriarLocalizacaoPedido(p.ArmazemId,p.Codigo,p.Tipo), ct); return CreatedAtAction(nameof(Obter), new { id = l.Id }, l);
    }
    [HttpPut("{id:long}")]
    public Task<LocalizacaoDto> Alterar(long id, AlterarLocalizacaoHttp p, CancellationToken ct) => service.Alterar(id, new AlterarLocalizacaoPedido(p.Codigo,p.Tipo), ct);
    [HttpPut("{id:long}/estado")]
    public Task<LocalizacaoDto> Estado(long id, EstadoLocalizacaoHttp p, CancellationToken ct) => service.Estado(id, p.Ativa!.Value, ct);
    [HttpGet("{id:long}/adjacentes")]
    public Task<Pagina<LocalizacaoDto>> Adjacentes(long id, CancellationToken ct,
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 20)
        => service.Adjacentes(id, numeroPagina, tamanhoPagina, ct);
}

[ApiController, Authorize(Policy = "AdministradorWeb"), Route("ligacoes")]
public sealed class LigacoesController(ILocalizacoesService service) : ControllerBase
{
    [HttpGet]
    public Task<Pagina<LigacaoDto>> Listar([FromQuery] long? armazemId, CancellationToken ct,
        [FromQuery] int numeroPagina = 1, [FromQuery] int tamanhoPagina = 20)
        => service.Ligacoes(armazemId, numeroPagina, tamanhoPagina, ct);
    [HttpPut("{localizacaoAId:long}/{localizacaoBId:long}")]
    public Task<LigacaoDto> Ligar(long localizacaoAId, long localizacaoBId, CancellationToken ct)
        => service.Ligar(localizacaoAId, localizacaoBId, ct);
    [HttpDelete("{localizacaoAId:long}/{localizacaoBId:long}")]
    public async Task<IActionResult> Remover(long localizacaoAId, long localizacaoBId, CancellationToken ct)
    {
        await service.RemoverLigacao(localizacaoAId, localizacaoBId, ct); return NoContent();
    }
}
