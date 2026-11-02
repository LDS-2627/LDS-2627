using Application.Tests;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Moq;

namespace DockIn.Application.UnitTests;

public class AlocacaoStockTestes
{
    private static readonly DateOnly Hoje = new(2026, 10, 16);

    private readonly Mock<IAutorizacao> autorizacao = new(MockBehavior.Strict);
    private readonly Mock<IInventarioRepository> repositorio = new(MockBehavior.Strict);
    private readonly AlocacaoStock servico;

    private readonly Artigo artigo = Artigo.Criar("Parafuso", null, UnidadeMedida.Unidade, false, 0m)
        .ComId(1);

    private readonly Armazem armazem = Armazem.Criar("Central", null)
        .ComId(1);

    private readonly Lote lote;

    private readonly Localizacao localOrigem = Localizacao.Criar(1, "A-01", "Prateleira")
        .ComId(10);

    private readonly Localizacao localDestino = Localizacao.Criar(1, "A-02", "Prateleira")
        .ComId(20);

    private readonly StockLocalizacao stockOrigem;
    private readonly StockLocalizacao stockDestino;

    private static AlocarStockDto Pedido(decimal quantidade = 30m) => new(5, 10, 20, quantidade);

    public AlocacaoStockTestes()
    {
        lote = Lote.Criar(artigo, armazem, "L-001", null, Hoje)
            .ComId(5);
        stockOrigem = StockLocalizacao.CriarVazio(localOrigem, lote)
            .Com(nameof(StockLocalizacao.Quantidade), 100m);
        stockDestino = StockLocalizacao.CriarVazio(localDestino, lote)
            .Com(nameof(StockLocalizacao.Quantidade), 20m);

        autorizacao.Setup(x => x.ExigirAlocacaoStock());
        repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync(lote);
        repositorio.Setup(x => x.ObterArtigoAsync(1))
            .ReturnsAsync(artigo);
        repositorio.Setup(x => x.ObterLocalizacaoAsync(10))
            .ReturnsAsync(localOrigem);
        repositorio.Setup(x => x.ObterLocalizacaoAsync(20))
            .ReturnsAsync(localDestino);
        repositorio.Setup(x => x.ObterArmazemAsync(1))
            .ReturnsAsync(armazem);
        repositorio.Setup(x => x.ObterStockAsync(localOrigem, lote))
            .ReturnsAsync(stockOrigem);
        repositorio.Setup(x => x.GarantirStockComQuantidadeZeroAsync(localDestino, lote))
            .ReturnsAsync(stockDestino);
        repositorio.Setup(x => x.GuardarAsync())
            .Returns(Task.CompletedTask);

        servico = new AlocacaoStock(autorizacao.Object, repositorio.Object);
    }

    [Fact]
    public async Task AlocarAsync_PedidoValido_MoveQuantidadeGuardaUmaVezEDevolveAsDuasExistencias()
    {
        var resposta = await servico.AlocarAsync(Pedido(30m));

        Assert.Equal(5, resposta.LoteId);
        Assert.Equal(new ExistenciaAlocadaDto(10, 70m, 1), resposta.Origem);
        Assert.Equal(new ExistenciaAlocadaDto(20, 50m, 1), resposta.Destino);
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Fact]
    public async Task AlocarAsync_TodaAQuantidade_DeixaAOrigemAZero()
    {
        var resposta = await servico.AlocarAsync(Pedido(100m));

        Assert.Equal(0m, resposta.Origem.Quantidade);
        Assert.Equal(120m, resposta.Destino.Quantidade);
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Fact]
    public async Task AlocarAsync_PedidoNulo_Recusa()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => servico.AlocarAsync(null!));
    }

    [Fact]
    public async Task AlocarAsync_SemPermissao_NaoChegaAoRepositorio()
    {
        autorizacao.Setup(x => x.ExigirAlocacaoStock())
            .Throws(new AcessoNegadoException("A alocação exige GestorStock na Web."));

        await Assert.ThrowsAsync<AcessoNegadoException>(() => servico.AlocarAsync(Pedido()));

        repositorio.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AlocarAsync_QuantidadeNaoPositiva_Recusa(int quantidade)
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido(quantidade)));

        repositorio.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlocarAsync_OrigemIgualAoDestino_Recusa()
    {
        var pedido = new AlocarStockDto(5, 10, 10, 1m);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(pedido));

        repositorio.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AlocarAsync_LoteInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync((Lote?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_ArtigoInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterArtigoAsync(1))
            .ReturnsAsync((Artigo?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public async Task AlocarAsync_LocalizacaoInexistente_DeveDarNaoEncontrado(long localizacaoId)
    {
        repositorio.Setup(x => x.ObterLocalizacaoAsync(localizacaoId))
            .ReturnsAsync((Localizacao?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_ArmazemDoLoteInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterArmazemAsync(1))
            .ReturnsAsync((Armazem?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_DestinoInativo_Recusa()
    {
        localDestino.Inativar();

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_ArmazemInativo_Recusa()
    {
        armazem.Inativar();

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_DestinoNoutroArmazem_Recusa()
    {
        var noutroArmazem = Localizacao.Criar(2, "B-01", "Prateleira")
            .ComId(20);
        repositorio.Setup(x => x.ObterLocalizacaoAsync(20))
            .ReturnsAsync(noutroArmazem);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_OrigemInativaContinuaPermitida()
    {
        localOrigem.Inativar();

        var resposta = await servico.AlocarAsync(Pedido(30m));

        Assert.Equal(70m, resposta.Origem.Quantidade);
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Fact]
    public async Task AlocarAsync_LoteNaoExisteNaOrigem_RecusaSemCriarDestino()
    {
        repositorio.Setup(x => x.ObterStockAsync(localOrigem, lote))
            .ReturnsAsync((StockLocalizacao?)null);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido()));

        repositorio.Verify(x => x.GarantirStockComQuantidadeZeroAsync(It.IsAny<Localizacao>(), It.IsAny<Lote>()),
            Times.Never);
        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Theory]
    [InlineData(101)]
    [InlineData(100.5)]
    public async Task AlocarAsync_AcimaDoDisponivelOuComDecimaisEmUnidade_RecusaSemAlterar(double quantidade)
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => servico.AlocarAsync(Pedido((decimal)quantidade)));

        Assert.Equal(100m, stockOrigem.Quantidade);
        Assert.Equal(20m, stockDestino.Quantidade);
        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task AlocarAsync_ConflitoAoGuardar_PropagaOConflito()
    {
        repositorio.Setup(x => x.GuardarAsync())
            .ThrowsAsync(new ConflitoException("O stock foi alterado."));

        await Assert.ThrowsAsync<ConflitoException>(() => servico.AlocarAsync(Pedido()));
    }
}