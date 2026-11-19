using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Domain.UnitTests.Apoio;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public class StockLocalizacaoTests
{
    private static readonly DateTimeOffset Agora = new(2026,
        10,
        16,
        12,
        0,
        0,
        TimeSpan.Zero);

    private readonly Artigo _artigo = Artigo.Criar("Artigo",
            null,
            UnidadeMedida.Unidade,
            false,
            0m)
        .ComId(5);

    private readonly Lote _lote;

    public StockLocalizacaoTests()
    {
        _lote = Lote.Criar(_artigo,
                NovoArmazem(),
                "L-001",
                null,
                new DateOnly(2026,
                    10,
                    16))
            .ComId(9);
    }

    [Trait("TestCase", "TC-UT-STK-46029")]
    [Fact]
    public void CriarVazio_ComLocalizacaoELote_ComecaSemQuantidade()
    {
        var stock = Existencia(102, 9);

        stock.LocalizacaoId.Should().Be(102);
        stock.LoteId.Should().Be(9);
        stock.Quantidade.Should().Be(0m);
    }

    [Trait("TestCase", "TC-UT-STK-46028")]
    [Fact]
    public void AlocarPara_ComQuantidadeParcial_MoveQuantidadeSemAlterarTotal()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        origem.AlocarPara(destino, 4m, _lote, _artigo);

        origem.Quantidade.Should().Be(6m);
        destino.Quantidade.Should().Be(4m);
    }

    [Trait("TestCase", "TC-UT-STK-46027")]
    [Fact]
    public void AlocarPara_TodaAQuantidade_DeixaOrigemAZero()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        origem.AlocarPara(destino, 10m, _lote, _artigo);

        origem.Quantidade.Should().Be(0m);
        destino.Quantidade.Should().Be(10m);
    }

    [Trait("TestCase", "TC-UT-STK-46026")]
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    [InlineData(11)]
    public void AlocarPara_QuantidadeInvalida_NaoAltera(double quantidade)
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        FluentActions.Invoking(() => origem.AlocarPara(destino,
            (decimal)quantidade,
            _lote,
            _artigo)).Should().Throw<ArgumentException>();

        origem.Quantidade.Should().Be(10m);
        destino.Quantidade.Should().Be(0m);
    }

    [Trait("TestCase", "TC-UT-STK-46025")]
    [Fact]
    public void AlocarPara_MesmaLocalizacaoOuOutroLote_Recusa()
    {
        var origem = Origem(10m);

        FluentActions.Invoking(() =>
            origem.AlocarPara(Existencia(101, 9), 1m, _lote, _artigo)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() =>
            origem.AlocarPara(Existencia(102, 99), 1m, _lote, _artigo)).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46024")]
    [Fact]
    public void AlocarPara_ArtigoQueNaoEDoLote_Recusa()
    {
        var outroArtigo = Artigo.Criar("Outro", null, UnidadeMedida.Unidade, false, 0m)
            .ComId(6);

        FluentActions.Invoking(() =>
            Origem(10m)
                .AlocarPara(Existencia(102, 9), 1m, _lote, outroArtigo)).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46023")]
    [Fact]
    public void RegistarEntrada_ComQuantidadeValida_SomaEDevolveMovimentoComQuantidadeResultante()
    {
        var stock = Origem(1m)
            .ComId(10);

        var movimento = stock.RegistarEntrada(2m, _lote, _artigo, 7, Agora);

        stock.Quantidade.Should().Be(3m);
        movimento.Tipo.Should().Be(TipoOperacaoStock.Entrada);
        movimento.QuantidadeResultante.Should().Be(3m);
        movimento.StockLocalizacaoId.Should().Be(10);
        movimento.UtilizadorId.Should().Be(7);
        movimento.Data.Should().Be(Agora);
        movimento.Justificacao.Should().BeNull();
    }

    [Trait("TestCase", "TC-UT-STK-46022")]
    [Fact]
    public void RegistarEntrada_LoteExpirado_Recusa()
    {
        // Válido quando foi criado (a 1 de outubro); a validade passou antes da data da entrada.
        var expirado = Lote.Criar(_artigo, NovoArmazem(), "L-VELHO", new DateOnly(2026, 10, 15),
                new DateOnly(2026, 10, 1))
            .ComId(9);

        FluentActions.Invoking(() => Origem(1m)
            .RegistarEntrada(1m, expirado, _artigo, 7, Agora)).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-STK-46021")]
    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    public void RegistarEntrada_QuantidadeInvalida_NaoAltera(double quantidade)
    {
        var stock = Origem(1m);

        FluentActions.Invoking(() => stock.RegistarEntrada((decimal)quantidade, _lote, _artigo, 7, Agora)).Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(1m);
    }

    [Trait("TestCase", "TC-UT-STK-46020")]
    [Fact]
    public void RegistarSaida_ComQuantidadeIgualAoSaldo_SubtraiAteZero()
    {
        var stock = Origem(10m);

        var movimento = stock.RegistarSaida(10m, _lote, _artigo, 7, Agora);

        stock.Quantidade.Should().Be(0m);
        movimento.Tipo.Should().Be(TipoOperacaoStock.Saida);
        movimento.QuantidadeResultante.Should().Be(0m);
    }

    [Trait("TestCase", "TC-UT-STK-46019")]
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    [InlineData(11)]
    public void RegistarSaida_QuantidadeInvalidaOuSuperiorAoDisponivel_NaoAlteraQuantidadeNemVersao(double quantidade)
    {
        var stock = Origem(10m)
            .Com(nameof(StockLocalizacao.Versao), 4L);

        FluentActions.Invoking(() => stock.RegistarSaida((decimal)quantidade, _lote, _artigo, 7, Agora)).Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(10m);
        stock.Versao.Should().Be(4);
    }

    [Trait("TestCase", "TC-UT-STK-46018")]
    [Fact]
    public void AlocarPara_ComQuantidadeValida_SobeAVersaoNaOrigemENoDestino()
    {
        var origem = Origem(10m)
            .Com(nameof(StockLocalizacao.Versao), 3L);
        var destino = Existencia(102, 9)
            .Com(nameof(StockLocalizacao.Versao), 7L);

        origem.AlocarPara(destino, 4m, _lote, _artigo);

        origem.Versao.Should().Be(4);
        destino.Versao.Should().Be(8);
    }

    [Trait("TestCase", "TC-UT-STK-46017")]
    [Fact]
    public void AlocarPara_Recusada_NaoAlteraQuantidadesNemVersoes()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        FluentActions.Invoking(() => origem.AlocarPara(destino, 11m, _lote, _artigo)).Should().Throw<ArgumentException>();

        origem.Quantidade.Should().Be(10m);
        destino.Quantidade.Should().Be(0m);
        origem.Versao.Should().Be(0);
        destino.Versao.Should().Be(0);
    }

    [Trait("TestCase", "TC-UT-STK-46016")]
    [Theory]
    [InlineData(0.001)]
    [InlineData(1.000)]
    [InlineData(12.500)]
    public void AlocarPara_ComLitroEQuantidadeValida_ConservaTotal(double quantidade)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m)
            .ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16))
            .ComId(9);
        var origem = Origem(12.500m);
        var destino = Existencia(102, 9);

        origem.AlocarPara(destino, (decimal)quantidade, loteLitro, artigoLitro);

        origem.Quantidade.Should().Be(12.500m - (decimal)quantidade);
        destino.Quantidade.Should().Be((decimal)quantidade);
    }

    [Trait("TestCase", "TC-UT-STK-46015")]
    [Theory]
    [InlineData(0.0001)]
    [InlineData(1.0005)]
    [InlineData(12.501)]
    public void AlocarPara_ComLitroEQuantidadeInvalida_NaoAlteraQuantidades(double quantidade)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m)
            .ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16))
            .ComId(9);
        var origem = Origem(12.500m);
        var destino = Existencia(102, 9);

        FluentActions.Invoking(() =>
            origem.AlocarPara(destino, (decimal)quantidade, loteLitro, artigoLitro)).Should().Throw<ArgumentException>();
        origem.Quantidade.Should().Be(12.500m);
        destino.Quantidade.Should().Be(0m);
    }

    [Trait("TestCase", "TC-UT-STK-46014")]
    [Theory]
    [InlineData(999_999_999_999_998, 1)]
    public void AlocarPara_ComDestinoAbaixoDoLimite_Aceita(long quantidadeNoDestino, long alocar)
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9)
            .Com(nameof(StockLocalizacao.Quantidade), (decimal)quantidadeNoDestino);

        origem.AlocarPara(destino, alocar, _lote, _artigo);

        origem.Quantidade.Should().Be(9m);
        destino.Quantidade.Should().Be(quantidadeNoDestino + alocar);
    }

    [Trait("TestCase", "TC-UT-STK-46013")]
    [Theory]
    [InlineData(999_999_999_999_998, 2)]
    public void AlocarPara_ComDestinoNoLimiteExcluido_NaoAlteraQuantidades(long quantidadeNoDestino, long alocar)
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9)
            .Com(nameof(StockLocalizacao.Quantidade), (decimal)quantidadeNoDestino);

        FluentActions.Invoking(() => origem.AlocarPara(destino, alocar, _lote, _artigo)).Should().Throw<ArgumentException>();
        origem.Quantidade.Should().Be(10m);
        destino.Quantidade.Should().Be(quantidadeNoDestino);
    }

    [Trait("TestCase", "TC-UT-STK-46012")]
    [Fact]
    public void RegistarSaida_ComQuantidadeValida_SobeAVersao()
    {
        var stock = Origem(10m).Com(nameof(StockLocalizacao.Versao), 4L);

        stock.RegistarSaida(3m, _lote, _artigo, 7, Agora);

        stock.Versao.Should().Be(5);
    }

    [Trait("TestCase", "TC-UT-STK-46011")]
    [Fact]
    public void RegistarSaida_ComQuantidadeValida_DevolveMovimentoComResponsavelEData()
    {
        var stock = Origem(10m).ComId(10);

        var movimento = stock.RegistarSaida(3m, _lote, _artigo, 7, Agora);

        movimento.Tipo.Should().Be(TipoOperacaoStock.Saida);
        movimento.StockLocalizacaoId.Should().Be(10);
        movimento.UtilizadorId.Should().Be(7);
        movimento.QuantidadeResultante.Should().Be(7m);
        movimento.Data.Should().Be(Agora);
        movimento.Justificacao.Should().BeNull();
    }

    [Trait("TestCase", "TC-UT-STK-46010")]
    [Theory]
    [InlineData(0.001)]
    [InlineData(12.500)]
    public void RegistarSaida_ComLitroEQuantidadeValida_AtualizaSaldoEMovimento(double quantidade)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m).ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16)).ComId(9);
        var stock = Origem(12.500m);

        var movimento = stock.RegistarSaida((decimal)quantidade, loteLitro, artigoLitro, 7, Agora);

        stock.Quantidade.Should().Be(12.500m - (decimal)quantidade);
        movimento.QuantidadeResultante.Should().Be(stock.Quantidade);
    }

    [Trait("TestCase", "TC-UT-STK-46009")]
    [Theory]
    [InlineData(12.501)]
    [InlineData(0.0001)]
    [InlineData(1.0005)]
    public void RegistarSaida_ComLitroEQuantidadeInvalida_NaoAlteraQuantidade(double quantidade)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m).ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16)).ComId(9);
        var stock = Origem(12.500m);

        FluentActions.Invoking(() =>
    stock.RegistarSaida((decimal)quantidade, loteLitro, artigoLitro, 7, Agora)).Should().Throw<ArgumentException>();
        stock.Quantidade.Should().Be(12.500m);
    }

    [Trait("TestCase", "TC-UT-STK-46008")]
    [Fact]
    public void RegistarSaida_ComArtigoInativoELoteExpirado_Aceita()
    {
        var artigoInativo = Artigo.Criar("Inativo", null, UnidadeMedida.Unidade, false, 0m).ComId(5);
        var loteExpirado = Lote.Criar(artigoInativo, NovoArmazem(), "L-VELHO", new DateOnly(2026, 10, 15),
            new DateOnly(2026, 10, 1)).ComId(9);
        artigoInativo.Desativar();
        var stock = Origem(10m);

        var movimento = stock.RegistarSaida(4m, loteExpirado, artigoInativo, 7, Agora);

        movimento.QuantidadeResultante.Should().Be(6m);
    }

    private static StockLocalizacao Origem(decimal quantidade)
    {
        return Existencia(101, 9)
            .Com(nameof(StockLocalizacao.Quantidade), quantidade);
    }

    // A existência fica ligada a uma localização e a um lote com estes Ids, como se viessem da base de dados.
    private static StockLocalizacao Existencia(long localizacaoId, long loteId)
    {
        var artigo = Artigo.Criar("Artigo", null, UnidadeMedida.Unidade, false, 0m)
            .ComId(5);
        var localizacao = Localizacao.Criar(1, $"A-{localizacaoId}", "Prateleira")
            .ComId(localizacaoId);
        var lote = Lote.Criar(artigo, NovoArmazem(), $"L-{loteId}", null, new DateOnly(2026, 10, 16))
            .ComId(loteId);

        return StockLocalizacao.CriarVazio(localizacao, lote);
    }

    private static Armazem NovoArmazem()
    {
        return Armazem.Criar("Central", null)
            .ComId(1);
    }
}
