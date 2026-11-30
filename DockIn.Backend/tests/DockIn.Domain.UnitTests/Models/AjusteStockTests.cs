using System.Globalization;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Domain.UnitTests.Apoio;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

[Trait("Area", "STK")]
[Trait("Issue", "I033")]
public sealed class AjusteStockTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);

    private static (StockLocalizacao Stock, Lote Lote, Artigo Artigo) Preparar(UnidadeMedida unidade)
    {
        var artigo = Artigo.Criar("Artigo", null, unidade, false, 0).ComId(5);
        var lote = Lote.Criar(artigo, Armazem.Criar("Central", null).ComId(1), "L", null,
            new DateOnly(2026, 10, 1)).ComId(9);
        var stock = StockLocalizacao.CriarVazio(Localizacao.Criar(1, "A", "Zona").ComId(101), lote).ComId(77)
            .Com(nameof(StockLocalizacao.Quantidade), 10m).Com(nameof(StockLocalizacao.Versao), 3L);
        return (stock, lote, artigo);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3301")]
    [InlineData(UnidadeMedida.Unidade, "0")]
    [InlineData(UnidadeMedida.Unidade, "1")]
    [InlineData(UnidadeMedida.Unidade, "25")]
    [InlineData(UnidadeMedida.Unidade, "999999999999999")]
    [InlineData(UnidadeMedida.Caixa, "0")]
    [InlineData(UnidadeMedida.Caixa, "1")]
    [InlineData(UnidadeMedida.Caixa, "25")]
    [InlineData(UnidadeMedida.Caixa, "999999999999999")]
    [InlineData(UnidadeMedida.Litro, "0")]
    [InlineData(UnidadeMedida.Litro, "0.001")]
    [InlineData(UnidadeMedida.Litro, "8.125")]
    [InlineData(UnidadeMedida.Litro, "999999999999999.999")]
    [InlineData(UnidadeMedida.Quilograma, "0")]
    [InlineData(UnidadeMedida.Quilograma, "0.001")]
    [InlineData(UnidadeMedida.Quilograma, "8.125")]
    [InlineData(UnidadeMedida.Quilograma, "999999999999999.999")]
    public void Ajustar_QuantidadeValida_DefineSaldoVersaoEComprovativo(UnidadeMedida unidade, string valor)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(unidade);
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);

        // Act
        var movimento = stock.Ajustar(quantidade, "  Contagem física  ", lote, artigo, 7, Agora);

        // Assert
        stock.Quantidade.Should().Be(quantidade);
        stock.Versao.Should().Be(4);
        movimento.Should().BeEquivalentTo(new
        {
            StockLocalizacaoId = 77L,
            UtilizadorId = 7L,
            Tipo = TipoOperacaoStock.Ajuste,
            QuantidadeResultante = quantidade,
            Justificacao = "Contagem física",
            Data = Agora
        });
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3302")]
    [InlineData(UnidadeMedida.Unidade, "-1")]
    [InlineData(UnidadeMedida.Unidade, "1000000000000000")]
    [InlineData(UnidadeMedida.Unidade, "1000000000000001")]
    [InlineData(UnidadeMedida.Caixa, "-1")]
    [InlineData(UnidadeMedida.Caixa, "1000000000000000")]
    [InlineData(UnidadeMedida.Caixa, "1000000000000001")]
    [InlineData(UnidadeMedida.Litro, "-0.001")]
    [InlineData(UnidadeMedida.Litro, "1000000000000000")]
    [InlineData(UnidadeMedida.Litro, "1000000000000000.001")]
    [InlineData(UnidadeMedida.Quilograma, "-0.001")]
    [InlineData(UnidadeMedida.Quilograma, "1000000000000000")]
    [InlineData(UnidadeMedida.Quilograma, "1000000000000000.001")]
    public void Ajustar_QuantidadeForaDosLimites_NaoAlteraSaldoNemVersao(UnidadeMedida unidade, string valor)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(unidade);
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);

        // Act
        var executar = () => stock.Ajustar(quantidade, "Contagem", lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentOutOfRangeException>();
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3303")]
    [InlineData(UnidadeMedida.Unidade, "1.001")]
    [InlineData(UnidadeMedida.Caixa, "1.001")]
    [InlineData(UnidadeMedida.Litro, "0.0001")]
    [InlineData(UnidadeMedida.Quilograma, "0.0001")]
    public void Ajustar_PrecisaoInvalida_NaoAlteraSaldoNemVersao(UnidadeMedida unidade, string valor)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(unidade);
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);

        // Act
        var executar = () => stock.Ajustar(quantidade, "Contagem", lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }

    // I095 — critério 3: a recusa da quantidade igual passa a estar no domínio.
    // Limites à volta do saldo atual (10): atual − δ e atual + δ aceites; o próprio saldo recusado.
    [Theory]
    [Trait("TestCase", "TC-UT-STK-9505")]
    [Trait("Issue", "I095")]
    [InlineData(UnidadeMedida.Unidade, "10")]
    [InlineData(UnidadeMedida.Caixa, "10")]
    [InlineData(UnidadeMedida.Litro, "10.000")]
    [InlineData(UnidadeMedida.Quilograma, "10")]
    public void Ajustar_QuantidadeIgualAAtual_RecusaSemMovimentoNemVersao(UnidadeMedida unidade, string valor)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(unidade);
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);

        // Act
        var executar = () => stock.Ajustar(quantidade, "Contagem", lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentException>().WithParameterName("novaQuantidade");
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-9506")]
    [Trait("Issue", "I095")]
    [InlineData(UnidadeMedida.Unidade, "9")]
    [InlineData(UnidadeMedida.Unidade, "11")]
    [InlineData(UnidadeMedida.Litro, "9.999")]
    [InlineData(UnidadeMedida.Litro, "10.001")]
    public void Ajustar_QuantidadeAUmDeltaDaAtual_AceitaEAvancaVersao(UnidadeMedida unidade, string valor)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(unidade);
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);

        // Act
        var movimento = stock.Ajustar(quantidade, "Contagem", lote, artigo, 7, Agora);

        // Assert
        stock.Quantidade.Should().Be(quantidade);
        stock.Versao.Should().Be(4);
        movimento.QuantidadeResultante.Should().Be(quantidade);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3304")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Ajustar_JustificacaoEmFalta_NaoAlteraSaldoNemVersao(string? justificacao)
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(UnidadeMedida.Unidade);

        // Act
        var executar = () => stock.Ajustar(8, justificacao!, lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentException>().WithParameterName("justificacao");
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3307")]
    [InlineData(25)]
    [InlineData(26)]
    [InlineData(27)]
    public void Ajustar_ValidadeOntemHojeOuAmanha_AceitaArtigoInativo(int dia)
    {
        // Arrange
        var (stock, _, artigo) = Preparar(UnidadeMedida.Unidade);
        var lote = Lote.Criar(artigo, Armazem.Criar("Central", null).ComId(1), "L",
            new DateOnly(2026, 10, dia), new DateOnly(2026, 10, 1)).ComId(9);
        artigo.Desativar();

        // Act
        var movimento = stock.Ajustar(8, "Contagem", lote, artigo, 7, Agora);

        // Assert
        stock.Quantidade.Should().Be(8m);
        stock.Versao.Should().Be(4);
        movimento.QuantidadeResultante.Should().Be(8m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3305")]
    public void Ajustar_LoteDeOutraExistencia_NaoAlteraSaldoNemVersao()
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(UnidadeMedida.Unidade);
        lote.ComId(99);

        // Act
        var executar = () => stock.Ajustar(8, "Contagem", lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3306")]
    public void Ajustar_ArtigoDeOutroLote_NaoAlteraSaldoNemVersao()
    {
        // Arrange
        var (stock, lote, artigo) = Preparar(UnidadeMedida.Unidade);
        artigo.ComId(99);

        // Act
        var executar = () => stock.Ajustar(8, "Contagem", lote, artigo, 7, Agora);

        // Assert
        executar.Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(3);
    }
}
