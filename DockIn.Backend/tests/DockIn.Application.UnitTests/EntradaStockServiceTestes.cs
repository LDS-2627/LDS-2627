using Application.Tests;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Servicos;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;
namespace DockIn.Application.UnitTests;

public class EntradaStockServiceTestes
{
    private readonly Mock<IEntradaStockRepository> repo = new(MockBehavior.Strict);
    private readonly Mock<ITransacaoEntradaStock> tx = new(MockBehavior.Strict);
    private readonly Mock<IOperadorEntradaAtual> operador = new(MockBehavior.Strict);
    private readonly Mock<IInventarioRepository> inventario = new(MockBehavior.Strict);
    private readonly EntradaStockService service;
    private readonly CancellationToken ct = CancellationToken.None;
    private static readonly DateTimeOffset Agora = new(2026, 10, 16, 12, 0, 0, TimeSpan.Zero);
    private static RegistarEntradaStockDto Pedido => new("101", "2.500", null,
        new("5", "  LOTE-01  ", new DateOnly(2027, 1, 30)));

    public EntradaStockServiceTestes()
    {
        operador.Setup(x => x.ExigirOperadorMobile()).Returns(7);
        repo.Setup(x => x.IniciarAsync(ct)).ReturnsAsync(tx.Object);
        tx.Setup(x => x.ObterDestinoAsync(101, ct)).ReturnsAsync(new DestinoParaEntrada(1, true, true));
        tx.Setup(x => x.ObterArtigoAsync(5, ct)).ReturnsAsync(new ArtigoParaEntrada(5, "Litro", true, true));
        tx.Setup(x => x.ExisteReferenciaAsync(5, "LOTE-01", ct)).ReturnsAsync(false);
        tx.Setup(x => x.CriarLoteAsync(5, 1, "LOTE-01", new DateOnly(2027, 1, 30), ct))
            .ReturnsAsync(new LoteEntrada(9, 5, 1, "LOTE-01", new DateOnly(2027, 1, 30)));
        tx.Setup(x => x.ObterOuCriarStockAsync(101, 9, ct)).ReturnsAsync(new StockEntrada(10, 2, 3m));
        tx.Setup(x => x.GuardarEntradaAsync(new StockEntrada(10, 2, 3m), 5.5m, 7, Agora, ct))
            .ReturnsAsync(new MovimentoEntrada(29, 10, 7, "Entrada", 5.5m, Agora));
        tx.Setup(x => x.ConfirmarAsync(ct)).Returns(Task.CompletedTask);
        tx.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);
        service = new(repo.Object, operador.Object, new Relogio(), inventario.Object);
    }

    [Fact]
    public async Task NovoLote_NormalizaReferenciaESomaEConfirma()
    {
        var resposta = await service.RegistarAsync(Pedido);
        Assert.Equal(29, resposta.OperacaoStockId);
        Assert.Equal(10, resposta.StockLocalizacaoId);
        Assert.Equal(7, resposta.UtilizadorId);
        Assert.Equal(TipoOperacaoStock.Entrada, resposta.Tipo);
        Assert.Equal(5.5m, resposta.QuantidadeResultante);
        Assert.Equal(Agora, resposta.Data);
        Assert.Null(resposta.Justificacao);

        tx.Verify(x => x.ConfirmarAsync(ct), Times.Once);
        tx.Verify(x => x.DisposeAsync(), Times.Once);
    }
    [Fact]
    public async Task LoteExistente_ResolveArtigoSemCriarLote()
    {
        tx.Setup(x => x.ObterLoteAsync(9, ct))
            .ReturnsAsync(new LoteEntrada(9, 5, 1, "LOTE-01", new DateOnly(2027, 1, 30)));
        await service.RegistarAsync(new("101", "2.5", "9"));
        tx.Verify(x => x.CriarLoteAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateOnly?>(), ct),
            Times.Never);
        tx.Verify(x => x.ConfirmarAsync(ct), Times.Once);
    }
    [Fact]
    public async Task LoteDeOutroArmazem_NaoEscreve()
    {
        tx.Setup(x => x.ObterLoteAsync(9, ct))
            .ReturnsAsync(new LoteEntrada(9, 5, 2, "LOTE-01", new DateOnly(2027, 1, 30)));
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => service.RegistarAsync(new("101", "2.5", "9")));
        tx.Verify(x => x.ObterOuCriarStockAsync(It.IsAny<long>(), It.IsAny<long>(), ct), Times.Never);
        tx.Verify(x => x.ConfirmarAsync(ct), Times.Never);
    }
    [Fact]
    public async Task NovoLote_ComecaNoArmazemDaLocalizacao()
    {
        await service.RegistarAsync(Pedido);
        tx.Verify(x => x.CriarLoteAsync(5, 1, "LOTE-01", new DateOnly(2027, 1, 30), ct), Times.Once);
    }
    [Theory]
    [InlineData(null, false)]
    [InlineData("9", true)]
    [InlineData("-1", false)]
    public async Task PedidoInvalido_NaoIniciaTransacao(string? lote, bool novo)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => service.RegistarAsync(
            new("101", "2", lote, novo ? Pedido.NovoLote : null)));
        repo.Verify(x => x.IniciarAsync(ct), Times.Never);
    }
    [Fact]
    public async Task ArtigoInativo_NaoConfirma()
    {
        tx.Setup(x => x.ObterArtigoAsync(5, ct)).ReturnsAsync(new ArtigoParaEntrada(5, "Litro", false, true));
        await Assert.ThrowsAsync<RecursoInativoException>(() => service.RegistarAsync(Pedido));
        tx.Verify(x => x.ConfirmarAsync(ct), Times.Never);
        tx.Verify(x => x.DisposeAsync(), Times.Once);
    }
    [Fact]
    public async Task DestinoInativo_NaoEscreve()
    {
        tx.Setup(x => x.ObterDestinoAsync(101, ct)).ReturnsAsync(new DestinoParaEntrada(1, true, false));
        await Assert.ThrowsAsync<RecursoInativoException>(() => service.RegistarAsync(Pedido));
        tx.Setup(x => x.ObterDestinoAsync(101, ct)).ReturnsAsync(new DestinoParaEntrada(1, false, true));
        await Assert.ThrowsAsync<RecursoInativoException>(() => service.RegistarAsync(Pedido));
        tx.Verify(x => x.ObterOuCriarStockAsync(It.IsAny<long>(), It.IsAny<long>(), ct), Times.Never);
    }
    [Fact]
    public async Task RegraValidadeDesconhecida_NaoAssumeValor()
    {
        tx.Setup(x => x.ObterArtigoAsync(5, ct)).ReturnsAsync(new ArtigoParaEntrada(5, "Litro", true, null));
        await Assert.ThrowsAsync<ConfiguracaoPendenteException>(() => service.RegistarAsync(Pedido));
    }
    [Fact]
    public async Task ReferenciaDuplicada_DeveDarConflito()
    {
        tx.Setup(x => x.ExisteReferenciaAsync(5, "LOTE-01", ct)).ReturnsAsync(true);
        await Assert.ThrowsAsync<ConflitoException>(() => service.RegistarAsync(Pedido));
        tx.Verify(x => x.ConfirmarAsync(ct), Times.Never);
    }
    [Fact]
    public async Task FalhaAoGuardar_NaoConfirmaEDescartaTransacao()
    {
        tx.Setup(x => x.GuardarEntradaAsync(It.IsAny<StockEntrada>(), It.IsAny<decimal>(), 7, Agora, ct))
            .ThrowsAsync(new InvalidOperationException("Falha de persistência simulada."));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegistarAsync(Pedido));
        tx.Verify(x => x.ConfirmarAsync(ct), Times.Never);
        tx.Verify(x => x.DisposeAsync(), Times.Once);
    }
    [Fact]
    public async Task SemPermissao_NaoAcedeAoRepositorio()
    {
        operador.Setup(x => x.ExigirOperadorMobile()).Throws(new AcessoNegadoException("Sem permissão."));
        await Assert.ThrowsAsync<AcessoNegadoException>(() => service.RegistarAsync(Pedido));
        repo.Verify(x => x.IniciarAsync(ct), Times.Never);
    }
    [Fact]
    [Trait("TestCase", "TC-UT-STK-3324")]
    [Trait("Area", "STK")]
    [Trait("Issue", "I033")]
    public async Task ObterAsync_MovimentoDeOutroOperador_DevolveNaoEncontrado()
    {
        // Arrange
        inventario.Setup(x => x.ObterMovimentoAsync(29, 7)).ReturnsAsync((OperacaoStock?)null);

        // Act
        var executar = () => service.ObterAsync("29");

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        inventario.Verify(x => x.ObterMovimentoAsync(29, 7), Times.Once);
    }
    [Theory]
    [Trait("TestCase", "TC-UT-STK-3325")]
    [Trait("Area", "STK")]
    [Trait("Issue", "I033")]
    [InlineData(TipoOperacaoStock.Entrada, null)]
    [InlineData(TipoOperacaoStock.Saida, null)]
    [InlineData(TipoOperacaoStock.Ajuste, "Contagem física")]
    public async Task ObterAsync_QualquerTipoDeMovimento_PreservaTipoEJustificacao(TipoOperacaoStock tipo, string? justificacao)
    {
        // Arrange
        var movimento = OperacaoStock.Criar(10, 7, tipo, 5.5m, justificacao, Agora).ComId(29);
        inventario.Setup(x => x.ObterMovimentoAsync(29, 7)).ReturnsAsync(movimento);

        // Act
        var resultado = await service.ObterAsync("29");

        // Assert
        resultado.Tipo.Should().Be(tipo);
        resultado.Justificacao.Should().Be(justificacao);
        resultado.OperacaoStockId.Should().Be(29);
        inventario.Verify(x => x.ObterMovimentoAsync(29, 7), Times.Once);
    }
    [Theory]
    [InlineData("1.0001")]
    [InlineData("1.00000000000000000000000000001")]
    public async Task PrecisaoExcessiva_NaoArredondaNemIniciaTransacao(string quantidade)
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => service.RegistarAsync(Pedido with { Quantidade = quantidade }));
        repo.Verify(x => x.IniciarAsync(ct), Times.Never);
    }
    private sealed class Relogio : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
