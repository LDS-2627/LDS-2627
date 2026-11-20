using DockIn.Application.DTOs.Alertas;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Application.Service;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public sealed class ConsultaValidadesServiceTests
{
    [Trait("TestCase", "TC-UT-STK-46050")]
    [Fact]
    public async Task ConsultarAsync_ComRelogioNoutroOffset_UsaDataUtcEPropagaFiltro()
    {
        var auth = new Mock<IAutorizacao>(MockBehavior.Strict);
        auth.Setup(x => x.ExigirConsultaExistencias());
        var clock = new Mock<TimeProvider>();
        clock.Setup(x => x.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 10, 20, 0, 30, 0, TimeSpan.FromHours(2)));
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var filtro = new FiltroValidadesDTO { Pesquisa = "  lote  ", LocalizacaoId = 101 };
        var esperado = new PaginaValidades([], 1, 30, 0, new DateOnly(2026, 10, 19), 30, true, false);
        using var cts = new CancellationTokenSource();
        var politicaEsperada = new PoliticaValidade
        {
            DataReferencia = new DateOnly(2026, 10, 19),
            AntecedenciaDias = 30,
            IncluirExpirados = true,
            IncluirQuantidadeZero = false
        };
        var filtroEsperado = new FiltroInventario { Pesquisa = "lote", LocalizacaoId = 101 };

        repo.Setup(x => x.ConsultarValidadesAsync(politicaEsperada, filtroEsperado))
            .ReturnsAsync(esperado);

        var resultado =
            await new ConsultaValidadesService(repo.Object, auth.Object, clock.Object)
                .ConsultarAsync(filtro);
        resultado.Itens.Should().BeEmpty();
        resultado.Total.Should().Be(esperado.Total);
        resultado.DataReferencia.Should().Be(esperado.DataReferencia);
        resultado.AntecedenciaDias.Should().Be(esperado.AntecedenciaDias);
        resultado.IncluirExpirados.Should().BeTrue();
        resultado.IncluirQuantidadeZero.Should().BeFalse();
        auth.Verify(x => x.ExigirConsultaExistencias(), Times.Once);
        repo.VerifyAll();
    }

    [Trait("TestCase", "TC-UT-STK-46049")]
    [Fact]
    public async Task ConsultarAsync_SemSessao_NaoConsultaRepositorio()
    {
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias())
            .Throws(new UnauthorizedAccessException());
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, auth.Object, TimeProvider.System);

        await FluentActions.Awaiting(() => service.ConsultarAsync(new FiltroValidadesDTO())).Should().ThrowExactlyAsync<UnauthorizedAccessException>();

        repo.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-STK-46048")]
    [Fact]
    public async Task ConsultarAsync_SemPermissao_NaoConsultaRepositorio()
    {
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias())
            .Throws(new AcessoNegadoException("Sem permissão."));
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, auth.Object, TimeProvider.System);

        await FluentActions.Awaiting(() => service.ConsultarAsync(new FiltroValidadesDTO())).Should().ThrowExactlyAsync<AcessoNegadoException>();

        repo.VerifyNoOtherCalls();
    }

    [Trait("TestCase", "TC-UT-STK-46047")]
    [Theory]
    [InlineData(0, 30, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 101, null)]
    [InlineData(int.MaxValue, 100, null)]
    [InlineData(1, 30, 0L)]
    [InlineData(1, 30, -1L)]
    public async Task ConsultarAsync_ComFiltrosInvalidos_Recusa(int pagina, int tamanho, long? id)
    {
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, Mock.Of<IAutorizacao>(), TimeProvider.System);
        await FluentActions.Awaiting(() => service.ConsultarAsync(new FiltroValidadesDTO
        {
            NumeroPagina = pagina,
            TamanhoPagina = tamanho,
            ArtigoId = id
        })).Should().ThrowExactlyAsync<ArgumentException>();
        repo.VerifyNoOtherCalls();
    }
}