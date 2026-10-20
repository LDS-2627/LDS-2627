using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Domain.UnitTests;

public class StockLocalizacaoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 16, 12, 0, 0, TimeSpan.Zero);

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

    [Fact]
    public void RegistarEntrada_SomaEDevolveMovimentoComQuantidadeResultante()
    {
        var stock = Com(Origem(1m), "Id", 10L);

        var movimento = stock.RegistarEntrada(2m, lote, artigo, 7, Agora);

        Assert.Equal(3m, stock.Quantidade);
        Assert.Equal(TipoOperacaoStock.Entrada, movimento.Tipo);
        Assert.Equal(3m, movimento.QuantidadeResultante);
        Assert.Equal(10, movimento.StockLocalizacaoId);
        Assert.Equal(7, movimento.UtilizadorId);
        Assert.Equal(Agora, movimento.Data);
        Assert.Null(movimento.Justificacao);
    }

    [Fact]
    public void RegistarEntrada_LoteExpirado_Recusa()
    {
        var expirado = Com(Com(Com((Lote)Activator.CreateInstance(typeof(Lote), nonPublic: true)!, "Id", 9L),
            "ArtigoId", 5L), "Validade", (DateOnly?)new DateOnly(2026, 10, 15));

        Assert.ThrowsAny<ArgumentException>(() => Origem(1m).RegistarEntrada(1m, expirado, artigo, 7, Agora));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    public void RegistarEntrada_QuantidadeInvalida_NaoAltera(double quantidade)
    {
        var stock = Origem(1m);

        Assert.ThrowsAny<ArgumentException>(() => stock.RegistarEntrada((decimal)quantidade, lote, artigo, 7, Agora));
        Assert.Equal(1m, stock.Quantidade);
    }

    [Fact]
    public void RegistarSaida_SubtraiAteZero()
    {
        var stock = Origem(10m);

        var movimento = stock.RegistarSaida(10m, lote, artigo, 7, Agora);

        Assert.Equal(0m, stock.Quantidade);
        Assert.Equal(TipoOperacaoStock.Saida, movimento.Tipo);
        Assert.Equal(0m, movimento.QuantidadeResultante);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    [InlineData(11)]
    public void RegistarSaida_QuantidadeInvalidaOuSuperiorAoDisponivel_NaoAltera(double quantidade)
    {
        var stock = Origem(10m);

        Assert.ThrowsAny<ArgumentException>(() => stock.RegistarSaida((decimal)quantidade, lote, artigo, 7, Agora));
        Assert.Equal(10m, stock.Quantidade);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Ajustar_DefineQuantidadeEGuardaJustificacao(double novaQuantidade)
    {
        var stock = Origem(10m);

        var movimento = stock.Ajustar((decimal)novaQuantidade, "  Contagem física  ", lote, artigo, 7, Agora);

        Assert.Equal((decimal)novaQuantidade, stock.Quantidade);
        Assert.Equal(TipoOperacaoStock.Ajuste, movimento.Tipo);
        Assert.Equal("Contagem física", movimento.Justificacao);
    }

    [Theory]
    [InlineData(-1, "Contagem")]
    [InlineData(1.5, "Contagem")]
    [InlineData(5, "   ")]
    public void Ajustar_QuantidadeNegativaPrecisaoOuSemJustificacao_NaoAltera(double novaQuantidade, string justificacao)
    {
        var stock = Origem(10m);

        Assert.ThrowsAny<ArgumentException>(() =>
            stock.Ajustar((decimal)novaQuantidade, justificacao, lote, artigo, 7, Agora));
        Assert.Equal(10m, stock.Quantidade);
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
