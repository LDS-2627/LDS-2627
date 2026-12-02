using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

// F013 — Saída de stock. Os 20 casos repõem, um a um, os testes da I032 apagados no commit 9448cc50 (I055),
// adaptados ao modelo de classes m3 v02 (IAutorizacao, RegistarSaidaDTO, StockLocalizacao.CriarVazio).
[Trait("Area", "STK")]
[Trait("Issue", "I095")]
public class SaidaServiceTests
{
    private static readonly DateOnly CriacaoDoLote = new(2026, 10, 1);
    private static readonly DateTimeOffset Agora = new(2026, 10, 24, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IInventarioRepository> _repositorio = new();
    private readonly Mock<IAutorizacao> _autorizacao = new();
    private readonly Mock<TimeProvider> _relogio = new();
    private readonly SaidaService _servico;

    private readonly Artigo _artigo = Artigo.Criar("Parafuso", null, UnidadeMedida.Unidade, false, 0m).ComId(1);
    private readonly Armazem _armazem = Armazem.Criar("Central", null).ComId(1);
    private readonly Localizacao _localizacao = Localizacao.Criar(1, "A-01", "Prateleira").ComId(10);
    private readonly Lote _lote;
    private readonly StockLocalizacao _stock;

    public SaidaServiceTests()
    {
        _lote = Lote.Criar(_artigo, _armazem, "L-001", null, CriacaoDoLote).ComId(5);
        _stock = StockLocalizacao.CriarVazio(_localizacao, _lote)
            .Com(nameof(StockLocalizacao.Quantidade), 100m)
            .ComId(77);

        _autorizacao.Setup(a => a.ExigirOperadorMobile()).Returns(7);
        _relogio.Setup(r => r.GetUtcNow()).Returns(Agora);
        _repositorio.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync(_lote);
        _repositorio.Setup(r => r.ObterArtigoAsync(1)).ReturnsAsync(_artigo);
        _repositorio.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync(_localizacao);
        _repositorio.Setup(r => r.ObterStockAsync(_localizacao, _lote)).ReturnsAsync(_stock);

        _servico = new SaidaService(_repositorio.Object, _autorizacao.Object, _relogio.Object);
    }

    private static RegistarSaidaDTO Pedido(decimal quantidade = 30m) => new(quantidade, 5, 10);

    // Prepara um artigo em Litro (3 casas decimais) com 12,500 L na localização 10.
    private StockLocalizacao PrepararOleo()
    {
        var oleo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0m).ComId(2);
        var loteOleo = Lote.Criar(oleo, _armazem, "L-OLEO", null, CriacaoDoLote).ComId(6);
        var stockOleo = StockLocalizacao.CriarVazio(_localizacao, loteOleo)
            .Com(nameof(StockLocalizacao.Quantidade), 12.500m)
            .ComId(78);
        _repositorio.Setup(r => r.ObterLoteAsync(6)).ReturnsAsync(loteOleo);
        _repositorio.Setup(r => r.ObterArtigoAsync(2)).ReturnsAsync(oleo);
        _repositorio.Setup(r => r.ObterStockAsync(_localizacao, loteOleo)).ReturnsAsync(stockOleo);
        return stockOleo;
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3201")]
    public async Task RegistarSaidaAsync_PedidoValido_ReduzAQuantidadeEDevolveOComprovativo()
    {
        // Arrange
        var pedido = Pedido(30m);

        // Act
        var resposta = await _servico.RegistarSaidaAsync(pedido);

        // Assert
        _stock.Quantidade.Should().Be(70m);
        _stock.Versao.Should().Be(1);
        resposta.StockLocalizacaoId.Should().Be(77);
        resposta.UtilizadorId.Should().Be(7);
        resposta.Tipo.Should().Be(TipoOperacaoStock.Saida);
        resposta.QuantidadeResultante.Should().Be(70m);
        resposta.Data.Should().Be(Agora);
        resposta.Justificacao.Should().BeNull();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3202")]
    public async Task RegistarSaidaAsync_PedidoValido_AdicionaOMovimento()
    {
        // Arrange
        var pedido = Pedido();

        // Act
        await _servico.RegistarSaidaAsync(pedido);

        // Assert
        _repositorio.Verify(r => r.AdicionarMovimento(It.Is<OperacaoStock>(o => o.Tipo == TipoOperacaoStock.Saida)),
            Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3203")]
    public async Task RegistarSaidaAsync_TodaAQuantidade_DeixaAExistenciaAZero()
    {
        // Arrange — limite superior: saída do saldo exato
        var pedido = Pedido(100m);

        // Act
        var resposta = await _servico.RegistarSaidaAsync(pedido);

        // Assert
        _stock.Quantidade.Should().Be(0m);
        resposta.QuantidadeResultante.Should().Be(0m);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3204")]
    public async Task RegistarSaidaAsync_SemPermissao_NaoGuarda()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirOperadorMobile())
            .Throws(new AcessoNegadoException("Operação reservada ao Operador no Mobile."));

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<AcessoNegadoException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3205")]
    public async Task RegistarSaidaAsync_SemSessao_NaoGuarda()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirOperadorMobile())
            .Throws(new UnauthorizedAccessException("É necessário iniciar sessão."));

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3206")]
    public async Task RegistarSaidaAsync_PedidoNulo_Recusa()
    {
        // Arrange
        RegistarSaidaDTO pedido = null!;

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3207")]
    public async Task RegistarSaidaAsync_LoteInexistente_DeveDarNaoEncontrado()
    {
        // Arrange
        _repositorio.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync((Lote?)null);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3208")]
    public async Task RegistarSaidaAsync_ArtigoInexistente_DeveDarNaoEncontrado()
    {
        // Arrange
        _repositorio.Setup(r => r.ObterArtigoAsync(1)).ReturnsAsync((Artigo?)null);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3209")]
    public async Task RegistarSaidaAsync_LocalizacaoInexistente_DeveDarNaoEncontrado()
    {
        // Arrange
        _repositorio.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync((Localizacao?)null);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<KeyNotFoundException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3210")]
    public async Task RegistarSaidaAsync_LoteNaoExisteNaLocalizacao_Recusa()
    {
        // Arrange
        _repositorio.Setup(r => r.ObterStockAsync(_localizacao, _lote)).ReturnsAsync((StockLocalizacao?)null);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3211")]
    public async Task RegistarSaidaAsync_QuantidadeZero_RecusaSemAlterar()
    {
        // Arrange — limite inferior: min − δ (a saída exige quantidade > 0)
        var pedido = Pedido(0m);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        _stock.Quantidade.Should().Be(100m);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3212")]
    public async Task RegistarSaidaAsync_QuantidadeNegativa_RecusaSemAlterar()
    {
        // Arrange
        var pedido = Pedido(-1m);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        _stock.Quantidade.Should().Be(100m);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3213")]
    public async Task RegistarSaidaAsync_DecimaisNumArtigoEmUnidade_RecusaSemAlterar()
    {
        // Arrange — Unidade tem 0 casas decimais; valores com casas a mais são recusados, nunca arredondados
        var pedido = Pedido(1.5m);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        _stock.Quantidade.Should().Be(100m);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3214")]
    public async Task RegistarSaidaAsync_AcimaDoDisponivel_RecusaSemAlterar()
    {
        // Arrange — limite superior: saldo + δ (δ = 1 em Unidade)
        var pedido = Pedido(101m);

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<ConflitoException>();
        _stock.Quantidade.Should().Be(100m);
        _stock.Versao.Should().Be(0);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3215")]
    public async Task RegistarSaidaAsync_ArtigoEmLitro_AceitaTresCasasDecimais()
    {
        // Arrange
        PrepararOleo();

        // Act
        var resposta = await _servico.RegistarSaidaAsync(new RegistarSaidaDTO(2.500m, 6, 10));

        // Assert
        resposta.QuantidadeResultante.Should().Be(10.000m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3216")]
    public async Task RegistarSaidaAsync_ArtigoEmLitro_RecusaQuatroCasasDecimais()
    {
        // Arrange
        var stockOleo = PrepararOleo();

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(new RegistarSaidaDTO(0.0001m, 6, 10));

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        stockOleo.Quantidade.Should().Be(12.500m);
        _repositorio.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3217")]
    public async Task RegistarSaidaAsync_LocalizacaoInativa_ContinuaPermitida()
    {
        // Arrange
        _localizacao.Inativar();

        // Act
        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        // Assert
        resposta.QuantidadeResultante.Should().Be(70m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3218")]
    public async Task RegistarSaidaAsync_ArtigoInativo_ContinuaPermitido()
    {
        // Arrange
        _artigo.Desativar();

        // Act
        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        // Assert
        resposta.QuantidadeResultante.Should().Be(70m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3219")]
    public async Task RegistarSaidaAsync_LoteExpirado_ContinuaPermitido()
    {
        // Arrange — válido quando foi criado (1 de outubro); expirou antes da saída (24 de outubro)
        var expirado = Lote.Criar(_artigo, _armazem, "L-VELHO", new DateOnly(2026, 10, 15), CriacaoDoLote).ComId(5);
        _repositorio.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync(expirado);
        _repositorio.Setup(r => r.ObterStockAsync(_localizacao, expirado)).ReturnsAsync(_stock);

        // Act
        var resposta = await _servico.RegistarSaidaAsync(Pedido(30m));

        // Assert
        resposta.QuantidadeResultante.Should().Be(70m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3220")]
    public async Task RegistarSaidaAsync_ConflitoAoGuardar_PropagaOConflito()
    {
        // Arrange
        _repositorio.Setup(r => r.GuardarAsync()).ThrowsAsync(new ConflitoException("O stock foi alterado."));

        // Act
        Func<Task> act = () => _servico.RegistarSaidaAsync(Pedido());

        // Assert
        await act.Should().ThrowAsync<ConflitoException>();
    }
}
