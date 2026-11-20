using System.Globalization;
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

[Trait("Area", "STK")]
[Trait("Issue", "I033")]
public sealed class AjusteInventarioServiceTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);
    private readonly Mock<IInventarioRepository> _repo = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> _operador = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> _relogio = new(MockBehavior.Strict);
    private readonly Artigo _artigo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0).ComId(1);
    private readonly Localizacao _local = Localizacao.Criar(1, "A", "Zona").ComId(10);
    private readonly Lote _lote;
    private readonly StockLocalizacao _stock;
    private readonly AjusteInventarioService _service;

    public AjusteInventarioServiceTests()
    {
        _lote = Lote.Criar(_artigo, Armazem.Criar("Central", null).ComId(1), "L", new DateOnly(2026, 1, 1),
            new DateOnly(2025, 12, 1)).ComId(5);
        _stock = StockLocalizacao.CriarVazio(_local, _lote).ComId(77)
            .Com(nameof(StockLocalizacao.Quantidade), 10m).Com(nameof(StockLocalizacao.Versao), 3L);
        _operador.Setup(o => o.ExigirOperadorMobile()).Returns(7);
        _relogio.Setup(r => r.GetUtcNow()).Returns(Agora);
        _repo.Setup(r => r.ObterStockAsync(_local, _lote)).ReturnsAsync(_stock);
        _repo.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync(_lote);
        _repo.Setup(r => r.ObterArtigoAsync(1)).ReturnsAsync(_artigo);
        _repo.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync(_local);
        _repo.Setup(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()));
        _repo.Setup(r => r.GuardarAsync()).Returns(Task.CompletedTask);
        _service = new AjusteInventarioService(_repo.Object, _operador.Object, _relogio.Object);
    }

    private static RegistarAjusteDTO Pedido(decimal quantidade = 8.125m, long versao = 3,
        string? justificacao = " Contagem física ") => new(10, 5, quantidade, justificacao, versao);

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3310")]
    [InlineData("0")]
    [InlineData("0.001")]
    [InlineData("8.125")]
    [InlineData("12.5")]
    [InlineData("999999999999999.999")]
    public async Task RegistarAsync_ContagemValida_GravaQuantidadeVersaoEComprovativo(string valor)
    {
        // Arrange
        var quantidade = decimal.Parse(valor, CultureInfo.InvariantCulture);
        var pedido = Pedido(quantidade);

        // Act
        var resultado = await _service.RegistarAsync(pedido);

        // Assert
        _stock.Quantidade.Should().Be(quantidade);
        _stock.Versao.Should().Be(4);
        resultado.Tipo.Should().Be(TipoOperacaoStock.Ajuste);
        resultado.QuantidadeResultante.Should().Be(quantidade);
        resultado.Justificacao.Should().Be("Contagem física");
        resultado.UtilizadorId.Should().Be(7);
        resultado.Data.Should().Be(Agora);
        _repo.Verify(r => r.AdicionarMovimento(It.Is<OperacaoStock>(m =>
            m.QuantidadeResultante == quantidade && m.StockLocalizacaoId == 77 &&
            m.Tipo == TipoOperacaoStock.Ajuste && m.Justificacao == "Contagem física" &&
            m.UtilizadorId == 7 && m.Data == Agora)), Times.Once);
        _repo.Verify(r => r.GuardarAsync(), Times.Once);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3311")]
    [InlineData(10)]
    [InlineData(8)]
    public async Task RegistarAsync_VersaoDesatualizada_RecusaAntesDeCompararQuantidade(double quantidade)
    {
        // Arrange: dependências e dados preparados no construtor.

        // Act
        var executar = () => _service.RegistarAsync(Pedido((decimal)quantidade, 2));

        // Assert
        await executar.Should().ThrowAsync<ConflitoException>();

        _stock.Quantidade.Should().Be(10m);
        _stock.Versao.Should().Be(3);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3312")]
    [InlineData(-0.001, "Contagem")]
    [InlineData(-1, "Contagem")]
    [InlineData(10, "Contagem")]
    [InlineData(1.0001, "Contagem")]
    [InlineData(1000000000000000, "Contagem")]
    [InlineData(8, null)]
    [InlineData(8, "")]
    [InlineData(8, "   ")]
    public async Task RegistarAsync_ContagemOuJustificacaoInvalida_RecusaSemAlterar(double quantidade, string? justificacao)
    {
        // Arrange: dependências e dados preparados no construtor.

        // Act
        var executar = () => _service.RegistarAsync(Pedido((decimal)quantidade, justificacao: justificacao));

        // Assert
        await executar.Should().ThrowAsync<PedidoInvalidoException>();

        _stock.Quantidade.Should().Be(10m);
        _stock.Versao.Should().Be(3);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3313")]
    [InlineData(UnidadeMedida.Unidade)]
    [InlineData(UnidadeMedida.Caixa)]
    public async Task RegistarAsync_UnidadeDiscretaComFracao_RecusaSemAlterar(UnidadeMedida unidade)
    {
        // Arrange
        _artigo.AlterarUnidade(unidade);

        // Act
        var executar = () => _service.RegistarAsync(Pedido(1.5m));

        // Assert
        await executar.Should().ThrowAsync<PedidoInvalidoException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3314")]
    public async Task RegistarAsync_InativosELoteExpirado_PermiteCorrigirContagem()
    {
        // Arrange
        _artigo.Desativar();
        _local.Inativar();

        // Act
        var resultado = await _service.RegistarAsync(Pedido());

        // Assert
        resultado.QuantidadeResultante.Should().Be(8.125m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3315")]
    public async Task RegistarAsync_ExistenciaEmFalta_NaoCriaStockNemMovimento()
    {
        // Arrange
        _repo.Setup(r => r.ObterStockAsync(_local, _lote))
            .ReturnsAsync((StockLocalizacao?)null);

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        _repo.Verify(r => r.GarantirStockComQuantidadeZeroAsync(It.IsAny<Localizacao>(), It.IsAny<Lote>()), Times.Never);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3316")]
    public async Task RegistarAsync_ArmazemIncompativel_RecusaSemGravar()
    {
        // Arrange
        _repo.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync(Localizacao.Criar(2, "B", "Zona").ComId(10));

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<ConflitoException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3317")]
    public async Task RegistarAsync_SemPermissao_NaoConsultaNemGrava()
    {
        // Arrange
        _operador.Setup(o => o.ExigirOperadorMobile()).Throws(new AcessoNegadoException("Sem permissão."));

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<AcessoNegadoException>();
        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-3318")]
    [InlineData(0, 5, 3)]
    [InlineData(-1, 5, 3)]
    [InlineData(10, 0, 3)]
    [InlineData(10, -1, 3)]
    [InlineData(10, 5, -1)]
    public async Task RegistarAsync_IdentificadoresOuVersaoInvalidos_NaoConsulta(long local, long lote, long versao)
    {
        // Arrange: dependências e dados preparados no construtor.

        // Act
        var executar = () => _service.RegistarAsync(Pedido() with { LocalizacaoId = local, LoteId = lote, VersaoObservada = versao });

        // Assert
        await executar.Should().ThrowAsync<ArgumentException>();
        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3319")]
    public async Task RegistarAsync_VersaoNoLimite_NaoAlteraNemGrava()
    {
        // Arrange
        _stock.Com(nameof(StockLocalizacao.Versao), long.MaxValue);

        // Act
        var executar = () => _service.RegistarAsync(Pedido(8, long.MaxValue));

        // Assert
        await executar.Should().ThrowAsync<ConflitoException>();
        _stock.Quantidade.Should().Be(10m);
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3320")]
    public async Task RegistarAsync_PedidoNulo_RecusaSemConsultar()
    {
        // Arrange
        RegistarAjusteDTO pedido = null!;

        // Act
        var executar = () => _service.RegistarAsync(pedido);

        // Assert
        await executar.Should().ThrowAsync<ArgumentNullException>();
        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3321")]
    public async Task RegistarAsync_LoteInexistente_RecusaSemGravar()
    {
        // Arrange
        _repo.Setup(r => r.ObterLoteAsync(5)).ReturnsAsync((Lote?)null);

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3322")]
    public async Task RegistarAsync_ArtigoInexistente_RecusaSemGravar()
    {
        // Arrange
        _repo.Setup(r => r.ObterArtigoAsync(1)).ReturnsAsync((Artigo?)null);

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-3323")]
    public async Task RegistarAsync_LocalizacaoInexistente_RecusaSemGravar()
    {
        // Arrange
        _repo.Setup(r => r.ObterLocalizacaoAsync(10)).ReturnsAsync((Localizacao?)null);

        // Act
        var executar = () => _service.RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        _repo.Verify(r => r.GuardarAsync(), Times.Never);
        _repo.Verify(r => r.AdicionarMovimento(It.IsAny<OperacaoStock>()), Times.Never);
    }
}
