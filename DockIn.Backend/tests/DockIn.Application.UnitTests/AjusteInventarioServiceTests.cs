using Application.Tests;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Moq;

namespace DockIn.Application.UnitTests;

public sealed class AjusteInventarioServiceTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);
    private readonly Mock<IInventarioRepository> _repo = new(MockBehavior.Strict);
    private readonly Mock<IOperadorEntradaAtual> _operador = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _relogio = new();
    private readonly Artigo _artigo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0).ComId(1);
    private readonly Localizacao _local = Localizacao.Criar(1, "A", "Zona").ComId(10);
    private readonly Lote _lote;
    private readonly StockLocalizacao _stock = StockLocalizacao.CriarVazio(10, 5).ComId(77)
        .Com(nameof(StockLocalizacao.Quantidade), 10m).Com(nameof(StockLocalizacao.Versao), 3L);
    private readonly AjusteInventarioService _service;

    public AjusteInventarioServiceTests()
    {
        _lote = Lote.Criar(_artigo, Armazem.Criar("Central", null).ComId(1), "L", new DateOnly(2026, 1, 1),
            new DateOnly(2025, 12, 1)).ComId(5);
        _operador.Setup(o => o.ExigirOperadorMobile()).Returns(7);
        _relogio.Setup(r => r.GetUtcNow()).Returns(Agora);
        _repo.Setup(r => r.ExecutarEmTransacaoAsync(It.IsAny<Func<Task<MovimentoStockDto>>>(),
                It.IsAny<CancellationToken>()))
            .Returns((Func<Task<MovimentoStockDto>> op, CancellationToken _) => op());
        _repo.Setup(r => r.ObterStockComBloqueioAsync(10, 5, It.IsAny<CancellationToken>())).ReturnsAsync(_stock);
        _repo.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync(_lote);
        _repo.Setup(r => r.ObterArtigoAsync(1)).ReturnsAsync(_artigo);
        _repo.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync(_local);
        _repo.Setup(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()));
        _repo.Setup(r => r.GuardarAsync()).Returns(Task.CompletedTask);
        _service = new AjusteInventarioService(_repo.Object, _operador.Object, _relogio.Object);
    }

    private static RegistarAjusteDto Pedido(decimal quantidade = 8.125m, long versao = 3,
        string? justificacao = " Contagem física ") => new(10, 5, quantidade, justificacao, versao);

    [Theory]
    [InlineData(0)]
    [InlineData(8.125)]
    [InlineData(12.5)]
    public async Task ContagemValida_GravaQuantidadeVersaoJustificacaoAutorEData(double quantidade)
    {
        var resultado = await _service.RegistarAsync(Pedido((decimal)quantidade));

        Assert.Equal((decimal)quantidade, _stock.Quantidade);
        Assert.Equal(4, _stock.Versao);
        Assert.Equal(TipoOperacaoStock.Ajuste, resultado.Tipo);
        Assert.Equal((decimal)quantidade, resultado.QuantidadeResultante);
        Assert.Equal("Contagem física", resultado.Justificacao);
        Assert.Equal(7, resultado.UtilizadorId);
        Assert.Equal(Agora, resultado.Data);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Once);
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(8)]
    public async Task VersaoDesatualizada_DaConflitoAntesDeCompararQuantidade(double quantidade)
    {
        await Assert.ThrowsAsync<ConflitoException>(() => _service.RegistarAsync(Pedido((decimal)quantidade, 2)));

        Assert.Equal(10m, _stock.Quantidade);
        Assert.Equal(3, _stock.Versao);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Theory]
    [InlineData(-1, "Contagem")]
    [InlineData(10, "Contagem")]
    [InlineData(1.0001, "Contagem")]
    [InlineData(1000000000000000, "Contagem")]
    [InlineData(8, null)]
    [InlineData(8, "")]
    [InlineData(8, "   ")]
    public async Task ContagemInvalida_RecusaSemAlterar(double quantidade, string? justificacao)
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _service.RegistarAsync(Pedido((decimal)quantidade, justificacao: justificacao)));

        Assert.Equal(10m, _stock.Quantidade);
        Assert.Equal(3, _stock.Versao);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Theory]
    [InlineData(UnidadeMedida.Unidade)]
    [InlineData(UnidadeMedida.Caixa)]
    public async Task UnidadeInteira_RecusaFracoes(UnidadeMedida unidade)
    {
        _artigo.AlterarUnidade(unidade);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => _service.RegistarAsync(Pedido(1.5m)));
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task InativosELoteExpirado_PermitemCorrigirAContagem()
    {
        _artigo.Desativar();
        _local.Inativar();

        var resultado = await _service.RegistarAsync(Pedido());

        Assert.Equal(8.125m, resultado.QuantidadeResultante);
    }

    [Fact]
    public async Task ExistenciaEmFalta_NaoCriaStock()
    {
        _repo.Setup(r => r.ObterStockComBloqueioAsync(10, 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((StockLocalizacao?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.RegistarAsync(Pedido()));
        _repo.Verify(r => r.GarantirStockComQuantidadeZeroAsync(It.IsAny<Localizacao>(), It.IsAny<Lote>()), Times.Never);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task ArmazemIncompativel_RecusaSemGravar()
    {
        _repo.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync(Localizacao.Criar(2, "B", "Zona").ComId(10));

        await Assert.ThrowsAsync<ConflitoException>(() => _service.RegistarAsync(Pedido()));
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task SemPermissao_NaoIniciaTransacao()
    {
        _operador.Setup(o => o.ExigirOperadorMobile()).Throws(new AcessoNegadoException("Sem permissão."));

        await Assert.ThrowsAsync<AcessoNegadoException>(() => _service.RegistarAsync(Pedido()));
        _repo.Verify(r => r.ExecutarEmTransacaoAsync(It.IsAny<Func<Task<MovimentoStockDto>>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancelamento_PropagaParaTransacaoEBloqueio()
    {
        using var cts = new CancellationTokenSource();

        await _service.RegistarAsync(Pedido(), cts.Token);

        _repo.Verify(r => r.ExecutarEmTransacaoAsync(It.IsAny<Func<Task<MovimentoStockDto>>>(), cts.Token), Times.Once);
        _repo.Verify(r => r.ObterStockComBloqueioAsync(10, 5, cts.Token), Times.Once);
    }

    [Theory]
    [InlineData(0, 5, 3)]
    [InlineData(10, -1, 3)]
    [InlineData(10, 5, -1)]
    public async Task IdentificadoresOuVersaoInvalidos_NaoConsulta(long local, long lote, long versao)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.RegistarAsync(Pedido() with { LocalizacaoId = local, LoteId = lote, VersaoObservada = versao }));
        _repo.Verify(r => r.ObterStockComBloqueioAsync(It.IsAny<long>(), It.IsAny<long>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task VersaoNoLimite_NaoAlteraNemGrava()
    {
        _stock.Com(nameof(StockLocalizacao.Versao), long.MaxValue);

        await Assert.ThrowsAsync<ConflitoException>(() => _service.RegistarAsync(Pedido(8, long.MaxValue)));
        Assert.Equal(10m, _stock.Quantidade);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task Consulta_FiltraPeloOperadorAutenticadoEConservaJustificacao()
    {
        var movimento = _stock.Ajustar(8m, "Contagem", _lote, _artigo, 7, Agora).ComId(123);
        _repo.Setup(r => r.ObterAjusteAsync(123, 7, It.IsAny<CancellationToken>())).ReturnsAsync(movimento);

        var resultado = await _service.ObterAsync(123);

        Assert.Equal("Contagem", resultado.Justificacao);
        Assert.Equal(123, resultado.OperacaoStockId);
        _repo.Verify(r => r.ObterAjusteAsync(123, 7, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConsultaNaoAutorizadaOuInexistente_DevolveNaoEncontrado()
    {
        _repo.Setup(r => r.ObterAjusteAsync(123, 7, It.IsAny<CancellationToken>())).ReturnsAsync((OperacaoStock?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.ObterAsync(123));
    }
}
