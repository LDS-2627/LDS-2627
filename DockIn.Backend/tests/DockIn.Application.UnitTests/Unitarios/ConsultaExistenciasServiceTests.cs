using System.Globalization;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using Moq;
using FluentAssertions;

namespace DockIn.Application.UnitTests.Unitarios;

public sealed class ConsultaExistenciasServiceTests
{
    private const long ArmazemPrincipal = 10;
    private const long OutroArmazem = 20;

    private const long LocalizacaoA = 1;
    private const long LocalizacaoB = 2;
    private const long LocalizacaoC = 3;
    private const long LocalizacaoD = 4;
    private const long LocalizacaoInexistente = 99;

    private const long Parafuso = 100;
    private const long Farinha = 101;

    private static readonly DateOnly Hoje = new(2026, 10, 15);

    private readonly Mock<IConsultaInventario> _repository;
    private readonly Mock<IAutorizacao> _autorizacao;
    private readonly Mock<TimeProvider> _relogio;
    private readonly ConsultaExistenciasService _service;

    public ConsultaExistenciasServiceTests()
    {
        _repository = new Mock<IConsultaInventario>(MockBehavior.Strict);
        _autorizacao = new Mock<IAutorizacao>(MockBehavior.Strict);
        _relogio = new Mock<TimeProvider>(MockBehavior.Strict);

        _autorizacao.Setup(a => a.ExigirConsultaExistencias());
        _relogio.Setup(r => r.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero));

        DefinirLocalizacoes();
        DefinirLigacoes();
        DefinirExistencias();

        _service = new ConsultaExistenciasService(_repository.Object, _autorizacao.Object, _relogio.Object);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-008")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_LocalizacaoSemRegistos_NaoTemStockNemRegistos()
    {
        // Arrange (sem existências)

        // Act
        LocalizacaoExistenciasDto resultado = await _service.ConsultarAsync(LocalizacaoA);

        // Assert
        resultado.TemStock.Should().BeFalse();
        resultado.TemRegistos.Should().BeFalse();
        resultado.Existencias.Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-009")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_ExistenciaComQuantidadeZero_TemRegistosMasNaoTemStock()
    {
        // Arrange
        DefinirExistencias(Existencia(LocalizacaoA, lote: 200, quantidade: 0m));

        // Act
        LocalizacaoExistenciasDto resultado = await _service.ConsultarAsync(LocalizacaoA);

        // Assert
        resultado.TemStock.Should().BeFalse();
        resultado.TemRegistos.Should().BeTrue();
        (resultado.Existencias.Should().ContainSingle().Which
            .Quantidade).Should().Be(0m);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-010")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_VariosArtigosELotes_DevolveCadaLinhaComASuaUnidadeEQuantidade()
    {
        // Arrange
        DefinirExistencias(
            Existencia(LocalizacaoA, lote: 200, quantidade: 3m),
            Existencia(LocalizacaoA, lote: 201, quantidade: 5m),
            Existencia(LocalizacaoA, lote: 202, quantidade: 1.250m, artigo: Farinha, unidade: "Quilograma"));

        // Act
        LocalizacaoExistenciasDto resultado = await _service.ConsultarAsync(LocalizacaoA);

        // Assert
        resultado.TemStock.Should().BeTrue();
        resultado.Existencias.Should().SatisfyRespectively(linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade).Should().Be((Parafuso, 200L, 3m, "Unidade")),
            linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade).Should().Be((Parafuso, 201L, 5m, "Unidade")),
            linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade).Should().Be((Farinha, 202L, 1.250m, "Quilograma")));
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-011")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_LocalizacaoInativa_ContinuaConsultavelComAtivaFalse()
    {
        // Arrange (B está inativa no cenário)

        // Act
        LocalizacaoExistenciasDto resultado = await _service.ConsultarAsync(LocalizacaoB);

        // Assert
        resultado.Ativa.Should().BeFalse();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-012")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_CalculoDaValidade_PedeAoRepositorioADataUtcDeHoje()
    {
        // Arrange (relógio fixo em 2026-10-15 12:00 UTC)

        // Act
        await _service.ConsultarAsync(LocalizacaoA);

        // Assert
        _repository.Verify(r => r.ObterExistenciasAsync(LocalizacaoA, Hoje), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-013")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_QualquerLocalizacao_SoUsaOperacoesDeLeitura()
    {
        // Arrange
        DefinirExistencias(Existencia(LocalizacaoB, lote: 200, quantidade: 2m));

        // Act
        await _service.ConsultarAsync(LocalizacaoB);

        // Assert
        _repository.Verify(r => r.ObterLocalizacaoAsync(LocalizacaoB), Times.Once);
        _repository.Verify(r => r.ObterExistenciasAsync(LocalizacaoB, Hoje), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-014")]
    [Trait("Area", "STK")]
    [InlineData(0)] // limite inferior inválido
    [InlineData(-1)] // abaixo do limite
    public async Task ConsultarAsync_IdentificadorNaoPositivo_LancaConsultaExistenciasInvalidaException(long id)
    {
        // Arrange (nada a preparar)

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(id);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<ConsultaExistenciasInvalidaException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-015")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_LocalizacaoInexistente_LancaLocalizacaoConsultaNaoEncontradaException()
    {
        // Arrange (99 não existe no cenário)

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(LocalizacaoInexistente);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<LocalizacaoConsultaNaoEncontradaException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-016")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_QuantidadeNegativa_LancaDadosConsultaInconsistentesException()
    {
        // Arrange
        DefinirExistencias(Existencia(LocalizacaoA, lote: 200, quantidade: -1m));

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-017")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_ExistenciaRepetida_LancaDadosConsultaInconsistentesException()
    {
        // Arrange
        var repetida = Existencia(LocalizacaoA, lote: 200, quantidade: 1m);
        DefinirExistencias(repetida, repetida);

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-018")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_MesmoArtigoComUnidadesDiferentes_LancaDadosConsultaInconsistentesException()
    {
        // Arrange
        DefinirExistencias(
            Existencia(LocalizacaoA, lote: 200, quantidade: 1m, unidade: "Unidade"),
            Existencia(LocalizacaoA, lote: 201, quantidade: 1m, unidade: "Quilograma"));

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-019")]
    [Trait("Area", "STK")]
    [InlineData("Unidade", "1.5")] //   1: fração não admitida
    [InlineData("Caixa", "0.001")] //   1: fração não admitida
    [InlineData("Quilograma", "1.0001")] //  = 0,001: uma casa a mais
    [InlineData("Litro", "0.0001")] //   0,001: uma casa a mais
    [InlineData("Desconhecida", "1")] // unidade fora da lista fechada
    public async Task
        ConsultarAsync_QuantidadeForaDaPrecisaoOuUnidadeDesconhecida_LancaDadosConsultaInconsistentesException(
            string unidade, string quantidade)
    {
        // Arrange
        decimal valor = decimal.Parse(quantidade, CultureInfo.InvariantCulture);
        DefinirExistencias(Existencia(LocalizacaoA, lote: 200, quantidade: valor, unidade: unidade));

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-020")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_LocalizacaoComUmaLigacao_DevolveSoAAdjacenteDireta()
    {
        // Arrange (A–B–C: C só é alcançável através de B)

        // Act
        var resultado = await _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        (resultado.Adjacentes.Should().ContainSingle().Which
            .LocalizacaoId).Should().Be(LocalizacaoB);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-021")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_LocalizacaoNoMeio_DevolveAmbosOsExtremos()
    {
        // Arrange (B liga a A e a C)

        // Act
        var resultado = await _service.ConsultarAdjacentesAsync(LocalizacaoB);

        // Assert
        resultado.Adjacentes.Select(l => l.LocalizacaoId).Should().Equal(new[] { LocalizacaoA, LocalizacaoC });
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-022")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_AdjacenteInativaComArtigoInativo_ContinuaVisivel()
    {
        // Arrange
        DefinirExistencias(Existencia(LocalizacaoB, lote: 200, quantidade: 2m, artigoAtivo: false));

        // Act
        var resultado = await _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        LocalizacaoExistenciasDto adjacente = resultado.Adjacentes.Should().ContainSingle().Which;
        adjacente.Ativa.Should().BeFalse();
        adjacente.TemStock.Should().BeTrue();
        (adjacente.Existencias.Should().ContainSingle().Which
            .ArtigoAtivo).Should().BeFalse();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-023")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_SemLigacoes_DevolveListaVazia()
    {
        // Arrange (D não tem ligações)

        // Act
        var resultado = await _service.ConsultarAdjacentesAsync(LocalizacaoD);

        // Assert
        resultado.Adjacentes.Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-024")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_QualquerLocalizacao_SoUsaOperacoesDeLeitura()
    {
        // Arrange (A liga só a B)

        // Act
        await _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        _repository.Verify(r => r.ObterLocalizacaoAsync(LocalizacaoA), Times.Once);
        _repository.Verify(r => r.ObterAdjacentesAsync(LocalizacaoA, ArmazemPrincipal), Times.Once);
        _repository.Verify(r => r.ObterLocalizacaoAsync(LocalizacaoB), Times.Once);
        _repository.Verify(r => r.ObterExistenciasAsync(LocalizacaoB, Hoje), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-025")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_AdjacenciaRepetida_DevolveUmaSoVez()
    {
        // Arrange
        DefinirAdjacentes(LocalizacaoA, LocalizacaoB, LocalizacaoB);

        // Act
        var resultado = await _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        resultado.Adjacentes.Should().ContainSingle();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-026")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_AdjacenteDeOutroArmazem_LancaDadosConsultaInconsistentesException()
    {
        // Arrange
        DefinirAdjacentes(LocalizacaoA, LocalizacaoD);

        // Act
        Func<Task> consultar = () => _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    [Theory]
    [Trait("TestCase", "TC-UT-STK-027")]
    [Trait("Area", "STK")]
    [InlineData(0)] // identificador inválido
    [InlineData(LocalizacaoA)] // a própria origem
    public async Task ConsultarAdjacentesAsync_AdjacenteInvalida_LancaDadosConsultaInconsistentesException(
        long adjacente)
    {
        // Arrange
        DefinirAdjacentes(LocalizacaoA, adjacente);

        // Act
        Func<Task> consultar = () => _service.ConsultarAdjacentesAsync(LocalizacaoA);

        // Assert
        await FluentActions.Awaiting(consultar).Should().ThrowExactlyAsync<DadosConsultaInconsistentesException>();
    }

    private void DefinirLocalizacoes()
    {
        _repository.Setup(r => r.ObterLocalizacaoAsync(It.IsAny<long>()))
            .ReturnsAsync((IdentificacaoConsultaDto?)null);
        _repository.Setup(r => r.ObterLocalizacaoAsync(LocalizacaoA))
            .ReturnsAsync(new IdentificacaoConsultaDto(LocalizacaoA, ArmazemPrincipal, "A", "Zona", true));
        _repository.Setup(r => r.ObterLocalizacaoAsync(LocalizacaoB))
            .ReturnsAsync(new IdentificacaoConsultaDto(LocalizacaoB, ArmazemPrincipal, "B", "Rack", false));
        _repository.Setup(r => r.ObterLocalizacaoAsync(LocalizacaoC))
            .ReturnsAsync(new IdentificacaoConsultaDto(LocalizacaoC, ArmazemPrincipal, "C", "Piso", true));
        _repository.Setup(r => r.ObterLocalizacaoAsync(LocalizacaoD))
            .ReturnsAsync(new IdentificacaoConsultaDto(LocalizacaoD, OutroArmazem, "D", "Zona", true));
    }

    private void DefinirLigacoes()
    {
        DefinirAdjacentes(LocalizacaoA, LocalizacaoB);
        DefinirAdjacentes(LocalizacaoB, LocalizacaoA, LocalizacaoC);
        DefinirAdjacentes(LocalizacaoD);
    }

    private void DefinirAdjacentes(long origem, params long[] adjacentes)
    {
        long armazem = origem == LocalizacaoD ? OutroArmazem : ArmazemPrincipal;
        _repository.Setup(r => r.ObterAdjacentesAsync(origem, armazem))
            .ReturnsAsync(adjacentes);
    }

    private void DefinirExistencias(params (long Local, ExistenciaResultado Linha)[] existencias)
    {
        _repository.Setup(r => r.ObterExistenciasAsync(It.IsAny<long>(), It.IsAny<DateOnly>()))
            .ReturnsAsync((long localizacaoId, DateOnly _) => existencias
                .Where(e => e.Local == localizacaoId)
                .Select(e => e.Linha)
                .ToArray());
    }

    private static (long Local, ExistenciaResultado Linha) Existencia(long local,
        long lote,
        decimal quantidade,
        long artigo = Parafuso,
        string unidade = "Unidade",
        bool artigoAtivo = true)
    {
        var linha = new ExistenciaResultado(StockLocalizacaoId: lote,
            ArtigoId: artigo,
            NomeArtigo: "Artigo " + artigo,
            ArtigoAtivo: artigoAtivo,
            LoteId: lote,
            ReferenciaLote: "Lote " + lote,
            Validade: null,
            Quantidade: quantidade,
            Expirado: false,
            Unidade: unidade,
            Versao: 0);

        return (local, linha);
    }
}