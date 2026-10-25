using Application.Tests;
using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Moq;

namespace DockIn.Application.UnitTests;

public class SaidaServiceTestes
{
    private static readonly DateOnly CriacaoDoLote = new(2026, 10, 1);
    private static readonly DateTimeOffset Agora = new(2026, 10, 24, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IInventarioRepository> _repositorio = new();
    private readonly Mock<IOperadorEntradaAtual> _operador = new();
    private readonly Mock<TimeProvider> _relogio = new();
    private readonly SaidaService _servico;

    private readonly Artigo _artigo = Artigo.Criar("Parafuso", null, UnidadeMedida.Unidade, false, 0m)
        .ComId(1);

    private readonly Armazem _armazem = Armazem.Criar("Central", null)
        .ComId(1);

    private readonly Localizacao _localizacao = Localizacao.Criar(1, "A-01", "Prateleira")
        .ComId(10);

    private readonly Lote _lote;
    private readonly StockLocalizacao _stock;

    private static RegistarSaidaDto Pedido(decimal quantidade = 30m)
    {
        return new(quantidade, 5, 10);
    }

    public SaidaServiceTestes()
    {
        _lote = Lote.Criar(_artigo, _armazem, "L-001", null, CriacaoDoLote)
            .ComId(5);
        _stock = StockLocalizacao.CriarVazio(10, 5)
            .Com(nameof(StockLocalizacao.Quantidade), 100m)
            .ComId(77);

        _operador.Setup(x => x.ExigirOperadorMobile())
            .Returns(7);
        _relogio.Setup(x => x.GetUtcNow())
            .Returns(Agora);
        _repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync(_lote);
        _repositorio.Setup(x => x.ObterArtigoAsync(1))
            .ReturnsAsync(_artigo);
        _repositorio.Setup(x => x.ObterLocalizacaoAsync(10))
            .ReturnsAsync(_localizacao);
        _repositorio.Setup(x => x.ObterStockAsync(_localizacao, _lote))
            .ReturnsAsync(_stock);
        _servico = new SaidaService(_repositorio.Object, _operador.Object, _relogio.Object);
    }

    [Fact]
    public async Task RegistarSaidaAsync_PedidoValido_ReduzAQuantidadeEDevolveOComprovativo()
    {
        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        Assert.Equal(70m, _stock.Quantidade);
        Assert.Equal(1, _stock.Versao);
        Assert.Equal(77, resposta.StockLocalizacaoId);
        Assert.Equal(7, resposta.UtilizadorId);
        Assert.Equal(TipoOperacaoStock.Saida, resposta.Tipo);
        Assert.Equal(70m, resposta.QuantidadeResultante);
        Assert.Equal(Agora, resposta.Data);
        Assert.Null(resposta.Justificacao);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Fact]
    public async Task RegistarSaidaAsync_PedidoValido_AdicionaOMovimento()
    {
        await _servico.RegistarSaidaAsync(Pedido());

        _repositorio.Verify(x => x.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Once);
    }

    [Fact]
    public async Task RegistarSaidaAsync_TodaAQuantidade_DeixaAExistenciaAZero()
    {
        var resposta = await _servico.RegistarSaidaAsync(Pedido(100m));

        Assert.Equal(0m, _stock.Quantidade);
        Assert.Equal(0m, resposta.QuantidadeResultante);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Fact]
    public async Task RegistarSaidaAsync_SemPermissao_NaoGuarda()
    {
        _operador.Setup(x => x.ExigirOperadorMobile())
            .Throws(new AcessoNegadoException("Operação reservada ao Operador no Mobile."));

        await Assert.ThrowsAsync<AcessoNegadoException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_SemSessao_NaoGuarda()
    {
        _operador.Setup(x => x.ExigirOperadorMobile())
            .Throws(new UnauthorizedAccessException("É necessário iniciar sessão."));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_PedidoNulo_Recusa()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _servico.RegistarSaidaAsync(null!));
    }

    [Fact]
    public async Task RegistarSaidaAsync_LoteInexistente_DeveDarNaoEncontrado()
    {
        _repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync((Lote?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_ArtigoInexistente_DeveDarNaoEncontrado()
    {
        _repositorio.Setup(x => x.ObterArtigoAsync(1))
            .ReturnsAsync((Artigo?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_LocalizacaoInexistente_DeveDarNaoEncontrado()
    {
        _repositorio.Setup(x => x.ObterLocalizacaoAsync(10))
            .ReturnsAsync((Localizacao?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_LoteNaoExisteNaLocalizacao_Recusa()
    {
        _repositorio.Setup(x => x.ObterStockAsync(_localizacao, _lote))
            .ReturnsAsync((StockLocalizacao?)null);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => _servico.RegistarSaidaAsync(Pedido()));

        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_QuantidadeZero_RecusaSemAlterar()
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => _servico.RegistarSaidaAsync(Pedido(0m)));

        Assert.Equal(100m, _stock.Quantidade);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_QuantidadeNegativa_RecusaSemAlterar()
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => _servico.RegistarSaidaAsync(Pedido(-1m)));

        Assert.Equal(100m, _stock.Quantidade);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_DecimaisNumArtigoEmUnidade_RecusaSemAlterar()
    {
        await Assert.ThrowsAsync<PedidoInvalidoException>(() => _servico.RegistarSaidaAsync(Pedido(1.5m)));

        Assert.Equal(100m, _stock.Quantidade);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_AcimaDoDisponivel_RecusaSemAlterar()
    {
        await Assert.ThrowsAsync<ConflitoException>(() => _servico.RegistarSaidaAsync(Pedido(101m)));

        Assert.Equal(100m, _stock.Quantidade);
        Assert.Equal(0, _stock.Versao);
        _repositorio.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Fact]
    public async Task RegistarSaidaAsync_ArtigoEmLitro_AceitaTresCasasDecimais()
    {
        var oleo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m)
            .ComId(2);
        var loteOleo = Lote.Criar(oleo, _armazem, "L-OLEO", null, CriacaoDoLote)
            .ComId(6);
        var stockOleo = StockLocalizacao.CriarVazio(10, 6)
            .Com(nameof(StockLocalizacao.Quantidade), 12.500m)
            .ComId(78);
        _repositorio.Setup(x => x.ObterLoteAsync(6))
            .ReturnsAsync(loteOleo);
        _repositorio.Setup(x => x.ObterArtigoAsync(2))
            .ReturnsAsync(oleo);
        _repositorio.Setup(x => x.ObterStockAsync(_localizacao, loteOleo))
            .ReturnsAsync(stockOleo);

        var resposta = await _servico.RegistarSaidaAsync(new RegistarSaidaDto(2.500m, 6, 10));

        Assert.Equal(10.000m, resposta.QuantidadeResultante);
    }

    [Fact]
    public async Task RegistarSaidaAsync_ArtigoEmLitro_RecusaQuatroCasasDecimais()
    {
        var oleo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m)
            .ComId(2);
        var loteOleo = Lote.Criar(oleo, _armazem, "L-OLEO", null, CriacaoDoLote)
            .ComId(6);
        var stockOleo = StockLocalizacao.CriarVazio(10, 6)
            .Com(nameof(StockLocalizacao.Quantidade), 12.500m)
            .ComId(78);
        _repositorio.Setup(x => x.ObterLoteAsync(6))
            .ReturnsAsync(loteOleo);
        _repositorio.Setup(x => x.ObterArtigoAsync(2))
            .ReturnsAsync(oleo);
        _repositorio.Setup(x => x.ObterStockAsync(_localizacao, loteOleo))
            .ReturnsAsync(stockOleo);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _servico.RegistarSaidaAsync(new RegistarSaidaDto(0.0001m, 6, 10)));

        Assert.Equal(12.500m, stockOleo.Quantidade);
    }

    [Fact]
    public async Task RegistarSaidaAsync_LocalizacaoInativa_ContinuaPermitida()
    {
        _localizacao.Inativar();

        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        Assert.Equal(70m, resposta.QuantidadeResultante);
    }

    [Fact]
    public async Task RegistarSaidaAsync_ArtigoInativo_ContinuaPermitido()
    {
        _artigo.Desativar();

        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        Assert.Equal(70m, resposta.QuantidadeResultante);
    }

    [Fact]
    public async Task RegistarSaidaAsync_LoteExpirado_ContinuaPermitido()
    {
        // Válido quando foi criado (1 de outubro); a validade passou antes da data da saída (24 de outubro).
        var expirado = Lote.Criar(_artigo, _armazem, "L-VELHO", new DateOnly(2026, 10, 15), CriacaoDoLote)
            .ComId(5);
        _repositorio.Setup(x => x.ObterLoteAsync(5))
            .ReturnsAsync(expirado);
        _repositorio.Setup(x => x.ObterStockAsync(_localizacao, expirado))
            .ReturnsAsync(_stock);

        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        Assert.Equal(70m, resposta.QuantidadeResultante);
    }

    [Fact]
    public async Task RegistarSaidaAsync_ConflitoAoGuardar_PropagaOConflito()
    {
        _repositorio.Setup(x => x.GuardarAsync())
            .ThrowsAsync(new ConflitoException("O stock foi alterado."));

        await Assert.ThrowsAsync<ConflitoException>(() => _servico.RegistarSaidaAsync(Pedido()));
    }
}
