using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Application.Service;
using Moq;

namespace DockIn.Application.UnitTests;

public sealed class ConsultaValidadesServiceTests
{
    [Fact]
    public async Task UsaDataUtcDoServidorEPropagaFiltroECancelamento()
    {
        var auth = new Mock<IAutorizacao>(MockBehavior.Strict);
        auth.Setup(x => x.ExigirConsultaExistencias());
        var clock = new Mock<TimeProvider>();
        clock.Setup(x => x.GetUtcNow()).Returns(new DateTimeOffset(2026, 10, 20, 0, 30, 0, TimeSpan.FromHours(2)));
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var filtro = new FiltroValidadesDto { Pesquisa = "  lote  ", LocalizacaoId = 101 };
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

        repo.Setup(x => x.ConsultarValidadesAsync(politicaEsperada, filtroEsperado, cts.Token))
            .ReturnsAsync(esperado);

        var resultado = await new ConsultaValidadesService(repo.Object, auth.Object, clock.Object).ConsultarAsync(filtro, cts.Token);
        Assert.Empty(resultado.Itens);
        Assert.Equal(esperado.Total, resultado.Total);
        Assert.Equal(esperado.DataReferencia, resultado.DataReferencia);
        Assert.Equal(esperado.AntecedenciaDias, resultado.AntecedenciaDias);
        Assert.True(resultado.IncluirExpirados);
        Assert.False(resultado.IncluirQuantidadeZero);
        auth.Verify(x => x.ExigirConsultaExistencias(), Times.Once);
        repo.VerifyAll();
    }

    [Fact]
    public async Task SemSessaoNaoConsultaRepositorio()
    {
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias())
            .Throws(new UnauthorizedAccessException());
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, auth.Object, TimeProvider.System);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ConsultarAsync(new FiltroValidadesDto()));

        repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SemPermissaoNaoConsultaRepositorio()
    {
        var auth = new Mock<IAutorizacao>();
        auth.Setup(x => x.ExigirConsultaExistencias())
            .Throws(new AcessoNegadoException("Sem permissão."));
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, auth.Object, TimeProvider.System);

        await Assert.ThrowsAsync<AcessoNegadoException>(
            () => service.ConsultarAsync(new FiltroValidadesDto()));

        repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 30, null)]
    [InlineData(1, 0, null)]
    [InlineData(1, 101, null)]
    [InlineData(int.MaxValue, 100, null)]
    [InlineData(1, 30, 0L)]
    [InlineData(1, 30, -1L)]
    public async Task RecusaFiltrosInvalidos(int pagina, int tamanho, long? id)
    {
        var repo = new Mock<IConsultaInventario>(MockBehavior.Strict);
        var service = new ConsultaValidadesService(repo.Object, Mock.Of<IAutorizacao>(), TimeProvider.System);
        await Assert.ThrowsAsync<ArgumentException>(() => service.ConsultarAsync(new FiltroValidadesDto
        {
            NumeroPagina = pagina,
            TamanhoPagina = tamanho,
            ArtigoId = id
        }));
        repo.VerifyNoOtherCalls();
    }
}
