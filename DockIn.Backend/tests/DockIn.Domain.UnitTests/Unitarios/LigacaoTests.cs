using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
namespace Domain.Tests;

public class LigacaoTests
{
    [Fact]
    public void OrdenaExtremosNosDoisSentidos()
    {
        var a = new Localizacao(1, 1, "A", "Zona", true);
        var b = new Localizacao(2, 1, "B", "Zona", true);
        var ida = new LigacaoLocalizacao(a, b);
        var volta = new LigacaoLocalizacao(b, a);
        Assert.Equal(ida.LocalizacaoAId, volta.LocalizacaoAId);
        Assert.Equal(ida.LocalizacaoBId, volta.LocalizacaoBId);
    }
    [Fact]
    public void RecusaLigacaoConsigoPropria()
    {
        var a = new Localizacao(1, 1, "A", "Zona", true);
        Assert.Throws<LigacaoInvalidaException>(() => new LigacaoLocalizacao(a, a));
    }
    [Fact]
    public void RecusaArmazensDiferentes()
    {
        var a = new Localizacao(1, 1, "A", "Zona", true);
        var b = new Localizacao(2, 2, "B", "Zona", true);
        Assert.Throws<LigacaoInvalidaException>(() => new LigacaoLocalizacao(a, b));
    }
}
