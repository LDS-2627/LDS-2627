using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public class AlocacaoStockTests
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

    private static AlocarStockDTO Pedido(decimal quantidade = 30m) => new(5, 10, 20, quantidade);

    public AlocacaoStockTests()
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

    [Trait("TestCase", "TC-UT-STK-46046")]
    [Fact]
    public async Task AlocarAsync_PedidoValido_MoveQuantidadeGuardaUmaVezEDevolveAsDuasExistencias()
    {
        var resposta = await servico.AlocarAsync(Pedido(30m));

        resposta.LoteId.Should().Be(5);
        resposta.Origem.Should().Be(new ExistenciaAlocadaDTO(10, 70m, 1));
        resposta.Destino.Should().Be(new ExistenciaAlocadaDTO(20, 50m, 1));
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-STK-46045")]
    [Fact]
    public async Task AlocarAsync_TodaAQuantidade_DeixaAOrigemAZero()
    {
        var resposta = await servico.AlocarAsync(Pedido(100m));

        resposta.Origem.Quantidade.Should().Be(0m);
        resposta.Destino.Quantidade.Should().Be(120m);
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-STK-46044")]
    [Fact]
    public async Task AlocarAsync_PedidoNulo_Recusa()
    {
        await FluentActions.Awaiting(() => servico.AlocarAsync(null!)).Should().ThrowExactlyAsync<ArgumentNullException>();
    }

    [Trait("TestCase", "TC-UT-STK-46043")]
    [Fact]
    public async Task AlocarAsync_SemPermissao_NaoChegaAoRepositorio()
    {
        autorizacao.Setup(x => x.ExigirAlocacaoStock())
            .Throws(new AcessoNegadoException("A alocação exige GestorStock na Web."));

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<AcessoNegadoException>();

        repositorio.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-STK-46042")]
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AlocarAsync_QuantidadeNaoPositiva_Recusa(int quantidade)
    {
        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido(quantidade))).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-STK-46041")]
    [Fact]
    public async Task AlocarAsync_OrigemIgualAoDestino_Recusa()
    {
        var pedido = new AlocarStockDTO(5, 10, 10, 1m);

        await FluentActions.Awaiting(() => servico.AlocarAsync(pedido)).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-STK-46040")]
    [Fact]
    public async Task AlocarAsync_LoteInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync((Lote?)null);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<KeyNotFoundException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46039")]
    [Fact]
    public async Task AlocarAsync_ArtigoInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterArtigoAsync(1))
            .ReturnsAsync((Artigo?)null);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<KeyNotFoundException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46038")]
    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public async Task AlocarAsync_LocalizacaoInexistente_DeveDarNaoEncontrado(long localizacaoId)
    {
        repositorio.Setup(x => x.ObterLocalizacaoAsync(localizacaoId))
            .ReturnsAsync((Localizacao?)null);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<KeyNotFoundException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46037")]
    [Fact]
    public async Task AlocarAsync_ArmazemDoLoteInexistente_DeveDarNaoEncontrado()
    {
        repositorio.Setup(x => x.ObterArmazemAsync(1))
            .ReturnsAsync((Armazem?)null);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<KeyNotFoundException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46036")]
    [Fact]
    public async Task AlocarAsync_DestinoInativo_Recusa()
    {
        localDestino.Inativar();

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46035")]
    [Fact]
    public async Task AlocarAsync_ArmazemInativo_Recusa()
    {
        armazem.Inativar();

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46034")]
    [Fact]
    public async Task AlocarAsync_DestinoNoutroArmazem_Recusa()
    {
        var noutroArmazem = Localizacao.Criar(2, "B-01", "Prateleira")
            .ComId(20);
        repositorio.Setup(x => x.ObterLocalizacaoAsync(20))
            .ReturnsAsync(noutroArmazem);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46033")]
    [Fact]
    public async Task AlocarAsync_ComOrigemInativa_PermiteAlocacao()
    {
        localOrigem.Inativar();

        var resposta = await servico.AlocarAsync(Pedido(30m));

        resposta.Origem.Quantidade.Should().Be(70m);
        repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-STK-46032")]
    [Fact]
    public async Task AlocarAsync_LoteNaoExisteNaOrigem_RecusaSemCriarDestino()
    {
        repositorio.Setup(x => x.ObterStockAsync(localOrigem, lote))
            .ReturnsAsync((StockLocalizacao?)null);

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        repositorio.Verify(x => x.GarantirStockComQuantidadeZeroAsync(It.IsAny<Localizacao>(), It.IsAny<Lote>()),
            Times.Never);
        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46031")]
    [Theory]
    [InlineData(101)]
    [InlineData(100.5)]
    public async Task AlocarAsync_AcimaDoDisponivelOuComDecimaisEmUnidade_RecusaSemAlterar(double quantidade)
    {
        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido((decimal)quantidade))).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        stockOrigem.Quantidade.Should().Be(100m);
        stockDestino.Quantidade.Should().Be(20m);
        repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46030")]
    [Fact]
    public async Task AlocarAsync_ConflitoAoGuardar_PropagaOConflito()
    {
        repositorio.Setup(x => x.GuardarAsync())
            .ThrowsAsync(new ConflitoException("O stock foi alterado."));

        await FluentActions.Awaiting(() => servico.AlocarAsync(Pedido())).Should().ThrowExactlyAsync<ConflitoException>();
    }
}