using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models.Consultas;
using DockIn.Application.Service;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Services;

[Trait("Issue", "I029")]
[Trait("Area", "STK")]
public sealed class ConsultaStockBaixoServiceTests
{
    [Fact]
    [Trait("TestCase", "TC-UT-STK-2901")]
    public async Task ConsultarAsync_RelogioComOffset_UsaUmaDataUtcEPropagaFiltroECancelamento()
    {
        // Arrange
        var auth = new Mock<IAutorizacao>(MockBehavior.Strict);
        auth.Setup(x => x.ExigirConsultaExistencias());
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        clock.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(2026, 10, 30, 0, 15, 0, TimeSpan.FromHours(2)));
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var filtro = new FiltroStockBaixoDto { ArtigoId = 7, Pesquisa = "  Farinha  ", NumeroPagina = 2 };
        var esperado = new Pagina<StockBaixoResultado>([], 2, 30, 0);
        using var cts = new CancellationTokenSource();
        var filtroEsperado = new CriterioStockBaixo { ArtigoId = 7, Pesquisa = "Farinha", NumeroPagina = 2 };
        repo.Setup(x => x.ConsultarAsync(new DateOnly(2026, 10, 29),
            filtroEsperado, cts.Token)).ReturnsAsync(esperado);
        var service = new ConsultaStockBaixoService(repo.Object, auth.Object, clock.Object);

        // Act
        var resultado = await service.ConsultarAsync(filtro, cts.Token);

        // Assert
        resultado.Should().BeSameAs(esperado);
        auth.Verify(x => x.ExigirConsultaExistencias(), Times.Once);
        clock.Verify(x => x.GetUtcNow(), Times.Once);
        repo.VerifyAll();
    }

    [Theory]
    [InlineData(0, 30, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 101, null)]
    [InlineData(1, 30, 0L)]
    [InlineData(1, 30, -1L)]
    [Trait("TestCase", "TC-UT-STK-2902")]
    public async Task ConsultarAsync_FiltroInvalido_RecusaAntesDeConsultar(int pagina, int tamanho, long? id)
    {
        // Arrange
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        var service = new ConsultaStockBaixoService(repo.Object, Mock.Of<IAutorizacao>(), clock.Object);

        // Act
        var act = () => service.ConsultarAsync(new FiltroStockBaixoDto
        { NumeroPagina = pagina, TamanhoPagina = tamanho, ArtigoId = id });

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
        repo.VerifyNoOtherCalls();
        clock.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-2903")]
    public async Task ConsultarAsync_SemPermissao_NaoConsultaRepositorioNemRelogio()
    {
        // Arrange
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias()).Throws(new AcessoNegadoException("Sem acesso."));
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        var service = new ConsultaStockBaixoService(repo.Object, auth.Object, clock.Object);

        // Act
        var act = () => service.ConsultarAsync(new FiltroStockBaixoDto());

        // Assert
        await act.Should().ThrowAsync<AcessoNegadoException>();
        repo.VerifyNoOtherCalls();
        clock.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(int.MaxValue, 1)]
    [InlineData(int.MaxValue, 100)]
    [Trait("TestCase", "TC-UT-STK-2904")]
    public async Task ConsultarAsync_LimitesValidos_EncaminhaPaginacao(int pagina, int tamanho)
    {
        // Arrange
        var filtro = new FiltroStockBaixoDto { NumeroPagina = pagina, TamanhoPagina = tamanho };
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var criterio = new CriterioStockBaixo { NumeroPagina = pagina, TamanhoPagina = tamanho };
        repo.Setup(x => x.ConsultarAsync(new DateOnly(2026, 10, 30), criterio, default))
            .ReturnsAsync(new Pagina<StockBaixoResultado>([], pagina, tamanho, 0));
        var clock = new Mock<TimeProvider>();
        clock.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero));
        var service = new ConsultaStockBaixoService(repo.Object, Mock.Of<IAutorizacao>(), clock.Object);

        // Act
        var resultado = await service.ConsultarAsync(filtro);

        // Assert
        resultado.NumeroPagina.Should().Be(pagina);
        resultado.TamanhoPagina.Should().Be(tamanho);
        repo.VerifyAll();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-2905")]
    public async Task ConsultarAsync_SemSessao_RecusaAntesDeConsultar()
    {
        // Arrange
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias()).Throws<UnauthorizedAccessException>();
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        var service = new ConsultaStockBaixoService(repo.Object, auth.Object, clock.Object);

        // Act
        var act = () => service.ConsultarAsync(new FiltroStockBaixoDto());

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        repo.VerifyNoOtherCalls();
        clock.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-2906")]
    public async Task ConsultarAsync_FiltroNulo_RecusaAntesDeConsultar()
    {
        // Arrange
        var repo = new Mock<IConsultaStockBaixoRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>(MockBehavior.Strict);
        var service = new ConsultaStockBaixoService(repo.Object, Mock.Of<IAutorizacao>(), clock.Object);

        // Act
        var act = () => service.ConsultarAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
        repo.VerifyNoOtherCalls();
        clock.VerifyNoOtherCalls();
    }
}
