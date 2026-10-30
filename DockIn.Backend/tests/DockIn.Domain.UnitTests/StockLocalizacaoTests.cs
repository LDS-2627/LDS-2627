using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Domain.Tests;

namespace DockIn.Domain.UnitTests;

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

    [Fact]
    public void CriarVazio_ComecaSemQuantidade()
    {
        var stock = Existencia(102, 9);

        Assert.Equal(102, stock.LocalizacaoId);
        Assert.Equal(9, stock.LoteId);
        Assert.Equal(0m, stock.Quantidade);
    }

    [Fact]
    public void AlocarPara_MoveQuantidadeSemAlterarTotal()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        origem.AlocarPara(destino, 4m, _lote, _artigo);

        Assert.Equal(6m, origem.Quantidade);
        Assert.Equal(4m, destino.Quantidade);
    }

    [Fact]
    public void AlocarPara_TodaAQuantidade_DeixaOrigemAZero()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        origem.AlocarPara(destino, 10m, _lote, _artigo);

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
        var destino = Existencia(102, 9);

        Assert.ThrowsAny<ArgumentException>(() => origem.AlocarPara(destino,
            (decimal)quantidade,
            _lote,
            _artigo));

        Assert.Equal(10m, origem.Quantidade);
        Assert.Equal(0m, destino.Quantidade);
    }

    [Fact]
    public void AlocarPara_MesmaLocalizacaoOuOutroLote_Recusa()
    {
        var origem = Origem(10m);

        Assert.ThrowsAny<ArgumentException>(() =>
            origem.AlocarPara(Existencia(101, 9), 1m, _lote, _artigo));
        Assert.ThrowsAny<ArgumentException>(() =>
            origem.AlocarPara(Existencia(102, 99), 1m, _lote, _artigo));
    }

    [Fact]
    public void AlocarPara_ArtigoQueNaoEDoLote_Recusa()
    {
        var outroArtigo = Artigo.Criar("Outro", null, UnidadeMedida.Unidade, false, 0m)
            .ComId(6);

        Assert.ThrowsAny<ArgumentException>(() =>
            Origem(10m)
                .AlocarPara(Existencia(102, 9), 1m, _lote, outroArtigo));
    }

    [Fact]
    public void RegistarEntrada_SomaEDevolveMovimentoComQuantidadeResultante()
    {
        var stock = Origem(1m)
            .ComId(10);

        var movimento = stock.RegistarEntrada(2m, _lote, _artigo, 7, Agora);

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
        // Válido quando foi criado (a 1 de outubro); a validade passou antes da data da entrada.
        var expirado = Lote.Criar(_artigo, NovoArmazem(), "L-VELHO", new DateOnly(2026, 10, 15),
                new DateOnly(2026, 10, 1))
            .ComId(9);

        Assert.ThrowsAny<ArgumentException>(() => Origem(1m)
            .RegistarEntrada(1m, expirado, _artigo, 7, Agora));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    public void RegistarEntrada_QuantidadeInvalida_NaoAltera(double quantidade)
    {
        var stock = Origem(1m);

        Assert.ThrowsAny<ArgumentException>(() => stock.RegistarEntrada((decimal)quantidade, _lote, _artigo, 7, Agora));
        Assert.Equal(1m, stock.Quantidade);
    }

    [Fact]
    public void RegistarSaida_SubtraiAteZero()
    {
        var stock = Origem(10m);

        var movimento = stock.RegistarSaida(10m, _lote, _artigo, 7, Agora);

        Assert.Equal(0m, stock.Quantidade);
        Assert.Equal(TipoOperacaoStock.Saida, movimento.Tipo);
        Assert.Equal(0m, movimento.QuantidadeResultante);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.5)]
    [InlineData(11)]
    public void RegistarSaida_QuantidadeInvalidaOuSuperiorAoDisponivel_NaoAlteraQuantidadeNemVersao(double quantidade)
    {
        var stock = Origem(10m)
            .Com(nameof(StockLocalizacao.Versao), 4L);

        Assert.ThrowsAny<ArgumentException>(() => stock.RegistarSaida((decimal)quantidade, _lote, _artigo, 7, Agora));
        Assert.Equal(10m, stock.Quantidade);
        Assert.Equal(4, stock.Versao);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Ajustar_DefineQuantidadeEGuardaJustificacao(double novaQuantidade)
    {
        var stock = Origem(10m);

        var movimento = stock.Ajustar((decimal)novaQuantidade, "  Contagem física  ", _lote, _artigo, 7, Agora);

        Assert.Equal((decimal)novaQuantidade, stock.Quantidade);
        Assert.Equal(TipoOperacaoStock.Ajuste, movimento.Tipo);
        Assert.Equal("Contagem física", movimento.Justificacao);
    }

    [Theory]
    [InlineData(-1, "Contagem")]
    [InlineData(1.5, "Contagem")]
    [InlineData(5, "   ")]
    public void Ajustar_QuantidadeNegativaPrecisaoOuSemJustificacao_NaoAltera(double novaQuantidade,
        string justificacao)
    {
        var stock = Origem(10m);

        Assert.ThrowsAny<ArgumentException>(() =>
            stock.Ajustar((decimal)novaQuantidade, justificacao, _lote, _artigo, 7, Agora));
        Assert.Equal(10m, stock.Quantidade);
    }

    [Fact]
    public void AlocarPara_SobeAVersaoNaOrigemENoDestino()
    {
        var origem = Origem(10m)
            .Com(nameof(StockLocalizacao.Versao), 3L);
        var destino = Existencia(102, 9)
            .Com(nameof(StockLocalizacao.Versao), 7L);

        origem.AlocarPara(destino, 4m, _lote, _artigo);

        Assert.Equal(4, origem.Versao);
        Assert.Equal(8, destino.Versao);
    }

    [Fact]
    public void AlocarPara_Recusada_NaoAlteraQuantidadesNemVersoes()
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9);

        Assert.ThrowsAny<ArgumentException>(() => origem.AlocarPara(destino, 11m, _lote, _artigo));

        Assert.Equal(10m, origem.Quantidade);
        Assert.Equal(0m, destino.Quantidade);
        Assert.Equal(0, origem.Versao);
        Assert.Equal(0, destino.Versao);
    }

    [Theory]
    [InlineData(0.001, true)]
    [InlineData(1.000, true)]
    [InlineData(12.500, true)]
    [InlineData(0.0001, false)]
    [InlineData(1.0005, false)]
    [InlineData(12.501, false)]
    public void AlocarPara_Litro_RespeitaTresCasasEODisponivel(double quantidade, bool aceita)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m)
            .ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16))
            .ComId(9);
        var origem = Origem(12.500m);
        var destino = Existencia(102, 9);

        if (aceita)
        {
            origem.AlocarPara(destino, (decimal)quantidade, loteLitro, artigoLitro);

            Assert.Equal(12.500m - (decimal)quantidade, origem.Quantidade);
            Assert.Equal((decimal)quantidade, destino.Quantidade);
        }
        else
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                origem.AlocarPara(destino, (decimal)quantidade, loteLitro, artigoLitro));
            Assert.Equal(12.500m, origem.Quantidade);
            Assert.Equal(0m, destino.Quantidade);
        }
    }

    [Theory]
    [InlineData(999_999_999_999_998, 1, true)]
    [InlineData(999_999_999_999_998, 2, false)]
    public void AlocarPara_DestinoNaFronteiraDoLimite(long quantidadeNoDestino, long alocar, bool aceita)
    {
        var origem = Origem(10m);
        var destino = Existencia(102, 9)
            .Com(nameof(StockLocalizacao.Quantidade), (decimal)quantidadeNoDestino);

        if (aceita)
        {
            origem.AlocarPara(destino, alocar, _lote, _artigo);

            Assert.Equal(9m, origem.Quantidade);
            Assert.Equal(quantidadeNoDestino + alocar, destino.Quantidade);
        }
        else
        {
            Assert.ThrowsAny<ArgumentException>(() => origem.AlocarPara(destino, alocar, _lote, _artigo));
            Assert.Equal(10m, origem.Quantidade);
            Assert.Equal(quantidadeNoDestino, destino.Quantidade);
        }
    }

    [Fact]
    public void RegistarSaida_SobeAVersao()
    {
        var stock = Origem(10m).Com(nameof(StockLocalizacao.Versao), 4L);

        stock.RegistarSaida(3m, _lote, _artigo, 7, Agora);

        Assert.Equal(5, stock.Versao);
    }

    [Fact]
    public void RegistarSaida_DevolveMovimentoComResponsavelEData()
    {
        var stock = Origem(10m).ComId(10);

        var movimento = stock.RegistarSaida(3m, _lote, _artigo, 7, Agora);

        Assert.Equal(TipoOperacaoStock.Saida, movimento.Tipo);
        Assert.Equal(10, movimento.StockLocalizacaoId);
        Assert.Equal(7, movimento.UtilizadorId);
        Assert.Equal(7m, movimento.QuantidadeResultante);
        Assert.Equal(Agora, movimento.Data);
        Assert.Null(movimento.Justificacao);
    }

    [Theory]
    [InlineData(0.001, true)]
    [InlineData(12.500, true)]
    [InlineData(12.501, false)]
    [InlineData(0.0001, false)]
    [InlineData(1.0005, false)]
    public void RegistarSaida_Litro_RespeitaTresCasasEODisponivel(double quantidade, bool aceita)
    {
        var artigoLitro = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m).ComId(5);
        var loteLitro = Lote.Criar(artigoLitro, NovoArmazem(), "L-OLEO", null, new DateOnly(2026, 10, 16)).ComId(9);
        var stock = Origem(12.500m);

        if (aceita)
        {
            var movimento = stock.RegistarSaida((decimal)quantidade, loteLitro, artigoLitro, 7, Agora);

            Assert.Equal(12.500m - (decimal)quantidade, stock.Quantidade);
            Assert.Equal(stock.Quantidade, movimento.QuantidadeResultante);
        }
        else
        {
            Assert.ThrowsAny<ArgumentException>(() =>
                stock.RegistarSaida((decimal)quantidade, loteLitro, artigoLitro, 7, Agora));
            Assert.Equal(12.500m, stock.Quantidade);
        }
    }

    [Fact]
    public void RegistarSaida_NaoExigeArtigoAtivoNemLoteValido()
    {
        var artigoInativo = Artigo.Criar("Inativo", null, UnidadeMedida.Unidade, false, 0m).ComId(5);
        var loteExpirado = Lote.Criar(artigoInativo, NovoArmazem(), "L-VELHO", new DateOnly(2026, 10, 15),
            new DateOnly(2026, 10, 1)).ComId(9);
        artigoInativo.Desativar();
        var stock = Origem(10m);

        var movimento = stock.RegistarSaida(4m, loteExpirado, artigoInativo, 7, Agora);

        Assert.Equal(6m, movimento.QuantidadeResultante);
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
