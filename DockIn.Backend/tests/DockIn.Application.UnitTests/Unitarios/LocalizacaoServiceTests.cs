using DockIn.Domain.Exceptions;
using Application.Tests.Apoio;
namespace Application.Tests;
public class LocalizacaoServiceTests
{
    [Fact]
    public async Task CriarEConsultar()
    {
        var c = new Cenario();
        var criado = await c.LocalizacaoService.CriarAsync(new(1," a ","Rack"));
        var obtido = await c.LocalizacaoService.ObterAsync(1,criado.LocalizacaoId);
        Assert.Equal("a",obtido.Codigo); Assert.Equal("Rack",obtido.Tipo); Assert.True(obtido.Ativo);
    }
    [Fact]
    public async Task CodigoDuplicadoNaoCriaRegisto()
    {
        var c = new Cenario();
        await c.LocalizacaoService.CriarAsync(new(1,"A","Rack"));
        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(()=>c.LocalizacaoService.CriarAsync(new(1," A ","Rack")));
        Assert.Single(c.Localizacoes);
    }
    [Fact]
    public async Task MesmoCodigoNoutroArmazemPermitido()
    {
        var c = new Cenario();
        await c.LocalizacaoService.CriarAsync(new(1,"A","Rack"));
        await c.LocalizacaoService.CriarAsync(new(2,"A","Rack"));
        Assert.Equal(2,c.Localizacoes.Count);
    }
    [Fact]
    public async Task ArmazemInexistenteRecusado()
    {
        var c = new Cenario();
        await Assert.ThrowsAsync<NotFoundException>(()=>c.LocalizacaoService.CriarAsync(new(99,"A","Rack")));
        Assert.Empty(c.Localizacoes);
    }
    [Fact]
    public async Task ArmazemInativoRecusado()
    {
        var c = new Cenario();
        await Assert.ThrowsAsync<DomainException>(()=>c.LocalizacaoService.CriarAsync(new(3,"A","Rack")));
        Assert.Empty(c.Localizacoes);
    }
    [Fact]
    public async Task AlterarDadosEEstado()
    {
        var c = new Cenario();
        var l=await c.LocalizacaoService.CriarAsync(new(1,"A","Rack"));
        await c.LocalizacaoService.AlterarAsync(1,l.LocalizacaoId,new("B","Piso"));
        var resultado=await c.LocalizacaoService.AlterarEstadoAsync(1,l.LocalizacaoId,false);
        Assert.Equal("B",resultado.Codigo); Assert.Equal("Piso",resultado.Tipo);Assert.False(resultado.Ativo);
        Assert.True((await c.LocalizacaoService.AlterarEstadoAsync(1,l.LocalizacaoId,true)).Ativo);
    }
    [Fact]
    public async Task EdicaoDuplicadaNaoAlteraDados()
    {
        var c = new Cenario();
        await c.LocalizacaoService.CriarAsync(new(1,"A","Rack"));
        var b=await c.LocalizacaoService.CriarAsync(new(1,"B","Piso"));
        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(()=>c.LocalizacaoService.AlterarAsync(1,b.LocalizacaoId,new("A","Zona")));
        var resultado=await c.LocalizacaoService.ObterAsync(1,b.LocalizacaoId);
        Assert.Equal("B",resultado.Codigo);Assert.Equal("Piso",resultado.Tipo);
    }
    [Theory][InlineData(0,5)][InlineData(1,0)][InlineData(1,101)]
    public async Task PaginacaoInvalidaRecusada(int pagina,int tamanho)
    {
        var c = new Cenario();
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(()=>c.LocalizacaoService.ListarAsync(pagina,tamanho));
    }
    [Fact]
    public async Task CodigosDistintosPorMaiusculasPermitidos()
    {
        var c = new Cenario();
        await c.LocalizacaoService.CriarAsync(new(1,"A","Rack"));
        await c.LocalizacaoService.CriarAsync(new(1,"a","Rack"));
        Assert.Equal(2,c.Localizacoes.Count);
    }
    [Fact]
    public async Task ArmazemInativoNaoPermiteEdicaoOuEstado()
    {
        var c = new Cenario();
        var a = await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        c.Armazens.Single(x=>x.ArmazemId==1).Inativar();
        await Assert.ThrowsAsync<DomainException>(()=>c.LocalizacaoService.AlterarAsync(1,a.LocalizacaoId,new("B","Piso")));
        await Assert.ThrowsAsync<DomainException>(()=>c.LocalizacaoService.AlterarEstadoAsync(1,a.LocalizacaoId,false));
        Assert.Equal("A",c.Localizacoes.Single().Codigo);
        Assert.True(c.Localizacoes.Single().Ativo);
    }

    [Fact]
    public async Task TipoVazioNaoCriaNemEditaLocalizacao()
    {
        var c = new Cenario();
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(()=>c.LocalizacaoService.CriarAsync(new(1,"A"," ")));
        Assert.Empty(c.Localizacoes);
        var a = await c.LocalizacaoService.CriarAsync(new(1,"A","Zona"));
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(()=>c.LocalizacaoService.AlterarAsync(1,a.LocalizacaoId,new("B"," ")));
        Assert.Equal("A",c.Localizacoes.Single().Codigo);
        Assert.Equal("Zona",c.Localizacoes.Single().Tipo);
    }
}
