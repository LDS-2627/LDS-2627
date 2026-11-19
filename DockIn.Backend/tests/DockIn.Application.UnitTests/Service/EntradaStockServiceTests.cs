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

public class EntradaStockServiceTests
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 16, 12, 0, 0, TimeSpan.Zero);
    private readonly Mock<IInventarioRepository> repo = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> operador = new(MockBehavior.Strict);
    private readonly Artigo artigo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, true, 0).ComId(5);
    private readonly Armazem armazem = Armazem.Criar("Central", null).ComId(1);
    private readonly Localizacao local = Localizacao.Criar(1, "A", "Zona").ComId(101);
    private readonly Lote lote;
    private readonly StockLocalizacao stock;
    private readonly EntradaStockService service;
    private static RegistarEntradaStockDTO Pedido => new(101, 2.5m, null,
        new(5, "  LOTE-01  ", new DateOnly(2027, 1, 30)));

    public EntradaStockServiceTests()
    {
        lote = Lote.Criar(artigo, armazem, "LOTE-01", new DateOnly(2027, 1, 30),
            DateOnly.FromDateTime(Agora.UtcDateTime)).ComId(9);
        stock = StockLocalizacao.CriarVazio(local, lote).ComId(10)
            .Com(nameof(StockLocalizacao.Quantidade), 3m);
        operador.Setup(x => x.ExigirOperadorMobile()).Returns(7);
        repo.Setup(x => x.ObterLocalizacaoAsync(101)).ReturnsAsync(local);
        repo.Setup(x => x.ObterArmazemAsync(1)).ReturnsAsync(armazem);
        repo.Setup(x => x.ObterArtigoAsync(5)).ReturnsAsync(artigo);
        repo.Setup(x => x.ObterLoteAsync(9)).ReturnsAsync(lote);
        repo.Setup(x => x.AdicionarLote(It.IsAny<Lote>())).Callback<Lote>(l => l.ComId(9));
        repo.Setup(x => x.GarantirStockComQuantidadeZeroAsync(local, It.IsAny<Lote>())).ReturnsAsync(stock);
        repo.Setup(x => x.AdicionarMovimento(It.IsAny<OperacaoStock>()));
        repo.Setup(x => x.GuardarAsync()).Returns(Task.CompletedTask);
        service = new(repo.Object, operador.Object, new Relogio());
    }

    [Trait("TestCase", "TC-UT-STK-46063")]
    [Fact]
    public async Task RegistarAsync_ComNovoLote_NormalizaReferenciaESomaEGuarda()
    {
        var resultado = await service.RegistarAsync(Pedido);
        resultado.StockLocalizacaoId.Should().Be(10);
        resultado.UtilizadorId.Should().Be(7);
        resultado.QuantidadeResultante.Should().Be(5.5m);
        resultado.Tipo.Should().Be(TipoOperacaoStock.Entrada);
        resultado.Data.Should().Be(Agora);
        repo.Verify(x => x.AdicionarLote(It.Is<Lote>(l => l.Referencia == "LOTE-01" && l.ArmazemId == 1)), Times.Once);
        repo.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-STK-46062")]
    [Fact]
    public async Task RegistarAsync_ComLoteExistente_NaoCriaNovoLote()
    {
        await service.RegistarAsync(new(101, 2.5m, 9));
        repo.Verify(x => x.AdicionarLote(It.IsAny<Lote>()), Times.Never);
        repo.Verify(x => x.GuardarAsync(), Times.Once);
    }

    [Trait("TestCase", "TC-UT-STK-46061")]
    [Fact]
    public async Task RegistarAsync_ComLoteDeOutroArmazem_NaoGrava()
    {
        lote.Com(nameof(Lote.ArmazemId), 2L);
        await FluentActions.Awaiting(() => service.RegistarAsync(new(101, 2.5m, 9))).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46060")]
    [Fact]
    public async Task RegistarAsync_SemLoteNovoNemExistente_Recusa()
    {
        await FluentActions.Awaiting(() => service.RegistarAsync(new(101, 2.5m,
            null, null))).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        repo.Verify(x => x.ObterLocalizacaoAsync(It.IsAny<long>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46059")]
    [Fact]
    public async Task RegistarAsync_ComLoteNovoEExistente_Recusa()
    {
        await FluentActions.Awaiting(() => service.RegistarAsync(new(101, 2.5m,
            9, Pedido.NovoLote))).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        repo.Verify(x => x.ObterLocalizacaoAsync(It.IsAny<long>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46058")]
    [Fact]
    public async Task RegistarAsync_ComArtigoInativo_NaoGrava()
    {
        artigo.Desativar();
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<RecursoInativoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46057")]
    [Fact]
    public async Task RegistarAsync_ComArmazemInativo_NaoGrava()
    {
        armazem.Inativar();
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<RecursoInativoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46056")]
    [Fact]
    public async Task RegistarAsync_ComLocalizacaoInativa_NaoGrava()
    {
        local.Inativar();
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<RecursoInativoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46055")]
    [Fact]
    public async Task RegistarAsync_ComValidadeObrigatoriaAusente_RecusaSemGravar()
    {
        await FluentActions.Awaiting(() => service.RegistarAsync(
            Pedido with { NovoLote = Pedido.NovoLote! with { Validade = null } })).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-STK-46054")]
    [Fact]
    public async Task RegistarAsync_ComReferenciaDuplicada_PropagaConflito()
    {
        repo.Setup(x => x.GuardarAsync()).ThrowsAsync(new ConflitoException("Referência existente."));
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<ConflitoException>();
    }

    [Trait("TestCase", "TC-UT-STK-46053")]
    [Fact]
    public async Task RegistarAsync_ComFalhaAoGuardar_NaoDevolveSucesso()
    {
        repo.Setup(x => x.GuardarAsync()).ThrowsAsync(new InvalidOperationException("Falha simulada."));
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<InvalidOperationException>();
    }

    [Trait("TestCase", "TC-UT-STK-46052")]
    [Fact]
    public async Task RegistarAsync_SemPermissao_NaoConsultaRepositorio()
    {
        operador.Setup(x => x.ExigirOperadorMobile()).Throws(new AcessoNegadoException("Sem acesso."));
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido)).Should().ThrowExactlyAsync<AcessoNegadoException>();
        repo.Verify(x => x.ObterLocalizacaoAsync(It.IsAny<long>()), Times.Never);
    }

    [Fact]
    [Trait("Issue", "I033")]
    [Trait("TestCase", "TC-UT-STK-3324")]
    public async Task ObterAsync_MovimentoDeOutroOperador_DevolveNaoEncontrado()
    {
        repo.Setup(x => x.ObterMovimentoAsync(29, 7)).ReturnsAsync((OperacaoStock?)null);
        await FluentActions.Awaiting(() => service.ObterAsync(29)).Should().ThrowExactlyAsync<KeyNotFoundException>();
        repo.Verify(x => x.ObterMovimentoAsync(29, 7), Times.Once);
    }

    [Theory]
    [Trait("Issue", "I033")]
    [Trait("TestCase", "TC-UT-STK-3325")]
    [InlineData(TipoOperacaoStock.Entrada, null)]
    [InlineData(TipoOperacaoStock.Saida, null)]
    [InlineData(TipoOperacaoStock.Ajuste, "Contagem física")]
    public async Task ObterAsync_QualquerMovimento_PreservaTipoEJustificacao(TipoOperacaoStock tipo, string? justificacao)
    {
        var movimento = OperacaoStock.Criar(stock, 7, tipo, 5.5m, justificacao, Agora).ComId(29);
        repo.Setup(x => x.ObterMovimentoAsync(29, 7)).ReturnsAsync(movimento);
        var resultado = await service.ObterAsync(29);
        resultado.Tipo.Should().Be(tipo);
        resultado.Justificacao.Should().Be(justificacao);
        resultado.OperacaoStockId.Should().Be(29);
    }

    [Trait("TestCase", "TC-UT-STK-46051")]
    [Theory]
    [InlineData("1.0001")]
    [InlineData("1.1234567")]
    public async Task RegistarAsync_ComPrecisaoExcessiva_NaoArredondaNemGrava(string valor)
    {
        var quantidade = decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture);
        await FluentActions.Awaiting(() => service.RegistarAsync(Pedido with { Quantidade = quantidade })).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        repo.Verify(x => x.GuardarAsync(), Times.Never);
    }

    private sealed class Relogio : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
