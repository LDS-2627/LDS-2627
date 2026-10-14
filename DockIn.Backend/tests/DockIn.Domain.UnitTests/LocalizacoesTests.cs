using DockIn.Domain;
using Xunit;
namespace DockIn.Domain.UnitTests;
public class LocalizacoesTests
{
 [Fact]public void CriacaoNormalizaTextoEMantemEstadoAtivo(){var l=Localizacao.Criar(1," A "," Zona ");Assert.Equal("A",l.Codigo);Assert.Equal("Zona",l.Tipo);Assert.True(l.Ativa);}
 [Theory][InlineData(0,"A","Zona")][InlineData(-1,"A","Zona")][InlineData(1," ","Zona")][InlineData(1,"A"," ")]
 public void RecusaDadosInvalidos(long a,string c,string t)=>Assert.Throws<RegraException>(()=>Localizacao.Criar(a,c,t));
 [Fact]public void InativarPreservaAssociacao(){var l=Localizacao.Criar(1,"A","Zona");l.Inativar();Assert.False(l.Ativa);Assert.Equal(1L,l.ArmazemId);l.Ativar();Assert.True(l.Ativa);}
 [Fact]public void EdicaoInvalidaNaoAlteraCodigo(){var l=Localizacao.Criar(1,"A","Zona");Assert.Throws<RegraException>(()=>l.AlterarDados("B"," "));Assert.Equal("A",l.Codigo);}
 [Fact]public void EdicaoNaoAlteraArmazem(){var l=Localizacao.Criar(1,"A","Zona");l.AlterarDados("B","Corredor");Assert.Equal(1L,l.ArmazemId);}
 [Theory][InlineData(5,2,2,5)][InlineData(2,5,2,5)]
 public void CanonizacaoIgualNosDoisSentidos(long a,long b,long x,long y)=>Assert.Equal((x,y),LigacaoLocalizacao.Canonizar(a,b));
 [Theory][InlineData(1,1)][InlineData(0,1)][InlineData(1,-1)]
 public void RecusaParInvalido(long a,long b)=>Assert.Throws<RegraException>(()=>LigacaoLocalizacao.Canonizar(a,b));
 [Fact]public void RecusaArmazensDiferentes(){var a=Localizacao.Criar(1,"A","Zona");var b=Localizacao.Criar(2,"B","Zona");Assert.Equal("ARMAZENS_DIFERENTES",Assert.Throws<RegraException>(()=>LigacaoLocalizacao.Criar(a,b)).Codigo);}
}
