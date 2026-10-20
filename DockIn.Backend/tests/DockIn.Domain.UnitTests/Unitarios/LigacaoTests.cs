using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
namespace Domain.Tests;

public class LigacaoTests
{
    [Fact]
    public void OrdenaExtremosNosDoisSentidos()
    {
        var a = Localizacao.Criar(1, "A", "Zona").ComId(1);
        var b = Localizacao.Criar(1, "B", "Zona").ComId(2);
        var ida = LigacaoLocalizacao.Criar(a, b);
        var volta = LigacaoLocalizacao.Criar(b, a);
        Assert.Equal(ida.LocalizacaoAId, volta.LocalizacaoAId);
        Assert.Equal(ida.LocalizacaoBId, volta.LocalizacaoBId);
    }
    [Fact]
    public void RecusaLigacaoConsigoPropria()
    {
        var a = Localizacao.Criar(1, "A", "Zona").ComId(1);
        Assert.Throws<LigacaoInvalidaException>(() => LigacaoLocalizacao.Criar(a, a));
    }
    [Fact]
    public void RecusaArmazensDiferentes()
    {
        var a = Localizacao.Criar(1, "A", "Zona").ComId(1);
        var b = Localizacao.Criar(2, "B", "Zona").ComId(2);
        Assert.Throws<LigacaoInvalidaException>(() => LigacaoLocalizacao.Criar(a, b));
    }
}
