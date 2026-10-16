using DockIn.Domain.Exceptions;
using Application.Tests.Apoio;
namespace Application.Tests;
public class LigacaoServiceTests
{
    [Fact]
    public async Task LigacaoInversaDuplicadaRecusada()
    {
        var c=new Cenario();
        var a=await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        var b=await c.LocalizacaoService.CriarAsync(new(1,"B","Zona"));
        await c.LigacaoService.CriarAsync(new(1,a.LocalizacaoId,b.LocalizacaoId));
        await Assert.ThrowsAsync<LigacaoDuplicadaException>(()=>c.LigacaoService.CriarAsync(new(1,b.LocalizacaoId,a.LocalizacaoId)));
        Assert.Single(c.Ligacoes);
    }
    [Fact]
    public async Task ArmazensDiferentesNaoCriamLigacao()
    {
        var c=new Cenario();
        var a=await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        var b=await c.LocalizacaoService.CriarAsync(new(2,"B","Zona"));
        await Assert.ThrowsAsync<LocalizacaoNaoEncontradaException>(()=>c.LigacaoService.CriarAsync(new(1,a.LocalizacaoId,b.LocalizacaoId)));
        Assert.Empty(c.Ligacoes);
    }
    [Fact]
    public async Task PropriaLocalizacaoRecusada()
    {
        var c=new Cenario();
        var a=await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        await Assert.ThrowsAsync<LigacaoInvalidaException>(()=>c.LigacaoService.CriarAsync(new(1,a.LocalizacaoId,a.LocalizacaoId)));
        Assert.Empty(c.Ligacoes);
    }
    [Fact]
    public async Task AdjacenciaDiretaPreservaEstadoERemocaoPreservaLocais()
    {
        var c=new Cenario();
        var a=await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        var b=await c.LocalizacaoService.CriarAsync(new(1,"B","Zona"));
        var d=await c.LocalizacaoService.CriarAsync(new(1,"C","Zona"));
        await c.LigacaoService.CriarAsync(new(1,a.LocalizacaoId,b.LocalizacaoId));
        await c.LigacaoService.CriarAsync(new(1,b.LocalizacaoId,d.LocalizacaoId));
        await c.LocalizacaoService.AlterarEstadoAsync(1,b.LocalizacaoId,false);
        var vizinho=Assert.Single(await c.LigacaoService.ObterAdjacentesAsync(1,a.LocalizacaoId));
        Assert.Equal(b.LocalizacaoId,vizinho.LocalizacaoId);Assert.False(vizinho.Ativo);
        await c.LigacaoService.RemoverAsync(1,b.LocalizacaoId,a.LocalizacaoId);
        Assert.Empty(await c.LigacaoService.ObterAdjacentesAsync(1,a.LocalizacaoId));
        Assert.Equal(3,c.Localizacoes.Count);
    }
    [Fact]
    public async Task ArmazemInativoNaoPermiteLigacao()
    {
        var c=new Cenario();
        var a=await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        var b=await c.LocalizacaoService.CriarAsync(new(1,"B","Zona"));
        c.Armazens.Single(x=>x.ArmazemId==1).Inativar();
        await Assert.ThrowsAsync<DomainException>(()=>c.LigacaoService.CriarAsync(new(1,a.LocalizacaoId,b.LocalizacaoId)));
        Assert.Empty(c.Ligacoes);
    }
}
