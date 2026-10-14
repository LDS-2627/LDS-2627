using DockIn.Application;
using DockIn.Domain;
using DockIn.TestSupport;
namespace DockIn.Application.UnitTests;
public class LocalizacoesServiceTests
{
 static readonly CancellationToken Ct=default;
 [Fact]public async Task CodigoDuplicadoNoMesmoArmazemRecusado(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);await s.Criar(new(1,"A","Zona"),Ct);var e=await Assert.ThrowsAsync<RegraException>(()=>s.Criar(new(1," A ","Zona"),Ct));Assert.Equal("CODIGO_DUPLICADO",e.Codigo);Assert.Single(r.Locais);}
 [Fact]public async Task CodigoIgualEmArmazensDiferentesPermitido(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);await s.Criar(new(1,"A","Zona"),Ct);await s.Criar(new(2,"A","Zona"),Ct);Assert.Equal(2,r.Locais.Count);}
 [Theory][InlineData(3,"ARMAZEM_INATIVO")][InlineData(9,"ARMAZEM_INEXISTENTE")]
 public async Task ArmazemInvalidoNaoCriaLocalizacao(long id,string code){var r=new FakeLocalizacoesRepository();var e=await Assert.ThrowsAsync<RegraException>(()=>new LocalizacoesService(r).Criar(new(id,"A","Zona"),Ct));Assert.Equal(code,e.Codigo);Assert.Empty(r.Locais);}
 [Fact]public async Task LigacaoInversaDuplicadaRecusada(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);var a=await s.Criar(new(1,"A","Zona"),Ct);var b=await s.Criar(new(1,"B","Zona"),Ct);await s.Ligar(a.Id,b.Id,Ct);var e=await Assert.ThrowsAsync<RegraException>(()=>s.Ligar(b.Id,a.Id,Ct));Assert.Equal("LIGACAO_DUPLICADA",e.Codigo);Assert.Single(r.Links);}
 [Fact]public async Task ArmazensDiferentesNaoCriamLigacao(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);var a=await s.Criar(new(1,"A","Zona"),Ct);var b=await s.Criar(new(2,"B","Zona"),Ct);await Assert.ThrowsAsync<RegraException>(()=>s.Ligar(a.Id,b.Id,Ct));Assert.Empty(r.Links);}
 [Fact]public async Task AdjacenciaApenasDiretaERemocaoPreservaLocais(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);var a=await s.Criar(new(1,"A","Zona"),Ct);var b=await s.Criar(new(1,"B","Zona"),Ct);var c=await s.Criar(new(1,"C","Zona"),Ct);await s.Ligar(a.Id,b.Id,Ct);await s.Ligar(b.Id,c.Id,Ct);var q=await s.Adjacentes(a.Id,1,20,Ct);Assert.Equal(b.Id,Assert.Single(q.Itens).Id);await s.RemoverLigacao(a.Id,b.Id,Ct);Assert.Equal(3,r.Locais.Count);Assert.Empty((await s.Adjacentes(a.Id,1,20,Ct)).Itens);}
 [Fact]public async Task ArmazemInativoImpedeEdicaoEEstado(){var r=new FakeLocalizacoesRepository();var s=new LocalizacoesService(r);var l=await s.Criar(new(1,"A","Zona"),Ct);r.Armazens[1]=false;await Assert.ThrowsAsync<RegraException>(()=>s.Alterar(l.Id,new("B","Corredor"),Ct));await Assert.ThrowsAsync<RegraException>(()=>s.Estado(l.Id,false,Ct));Assert.Equal("A",r.Locais.Single().Codigo);Assert.True(r.Locais.Single().Ativa);}
}
