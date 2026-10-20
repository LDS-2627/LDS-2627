using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Domain.UnitTests;

public class StockLocalizacaoTests
{
    private readonly Artigo artigo = Com(Artigo.Criar("Artigo", null, UnidadeMedida.Unidade, 0m), "Id", 5L);
    private readonly Lote lote = Com(Com((Lote)Activator.CreateInstance(typeof(Lote), nonPublic: true)!, "Id", 9L),
        "ArtigoId", 5L);

    [Fact]
    public void CriarVazio_ComecaSemQuantidade()
    {
        var stock = StockLocalizacao.CriarVazio(102, 9);

        Assert.Equal(102, stock.LocalizacaoId);
        Assert.Equal(9, stock.LoteId);
        Assert.Equal(0m, stock.Quantidade);
    }

    [Fact]
    public void AlocarPara_MoveQuantidadeSemAlterarTotal()
    {
        var origem = Origem(10m);
        var destino = StockLocalizacao.CriarVazio(102, 9);

        origem.AlocarPara(destino, 4m, lote, artigo);

        Assert.Equal(6m, origem.Quantidade);
        Assert.Equal(4m, destino.Quantidade);
    }

    [Fact]
    public void AlocarPara_TodaAQuantidade_DeixaOrigemAZero()
    {
        var origem = Origem(10m);
        var destino = StockLocalizacao.CriarVazio(102, 9);

        origem.AlocarPara(destino, 10m, lote, artigo);

        Assert.Equal(0m, origem.Quantidade);
        Assert.Equal(10m, destino.Quantidade);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    [InlineData(11)]
    public void AlocarPara_QuantidadeInvalida_NaoAltera(double quantidade)
    {
        var origem = Origem(10m);
        var destino = StockLocalizacao.CriarVazio(102, 9);

        Assert.ThrowsAny<ArgumentException>(() => origem.AlocarPara(destino, (decimal)quantidade, lote, artigo));
        Assert.Equal(10m, origem.Quantidade);
        Assert.Equal(0m, destino.Quantidade);
    }

    [Fact]
    public void AlocarPara_MesmaLocalizacaoOuOutroLote_Recusa()
    {
        var origem = Origem(10m);

        Assert.ThrowsAny<ArgumentException>(() =>
            origem.AlocarPara(StockLocalizacao.CriarVazio(101, 9), 1m, lote, artigo));
        Assert.ThrowsAny<ArgumentException>(() =>
            origem.AlocarPara(StockLocalizacao.CriarVazio(102, 99), 1m, lote, artigo));
    }

    [Fact]
    public void AlocarPara_ArtigoQueNaoEDoLote_Recusa()
    {
        var outroArtigo = Com(Artigo.Criar("Outro", null, UnidadeMedida.Unidade, 0m), "Id", 6L);

        Assert.ThrowsAny<ArgumentException>(() =>
            Origem(10m).AlocarPara(StockLocalizacao.CriarVazio(102, 9), 1m, lote, outroArtigo));
    }

    private static StockLocalizacao Origem(decimal quantidade)
    {
        return Com(StockLocalizacao.CriarVazio(101, 9), "Quantidade", quantidade);
    }

    // Simula o estado vindo da base de dados; o domínio não o expõe para escrita.
    private static T Com<T>(T entidade, string propriedade, object valor)
        where T : class
    {
        typeof(T).GetProperty(propriedade)!.SetValue(entidade, valor);
        return entidade;
    }
}
