using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using Moq;

namespace DockIn.Application.UnitTests.Unitarios;

public sealed class ConsultaExistenciasAutorizacaoTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SemSessaoRecusaAntesDeAcederAoRepositorio(bool adjacentes)
    {
        var repository = new Mock<IConsultaExistenciasRepository>(MockBehavior.Strict);
        var autorizacao = new Mock<IAutorizacao>(MockBehavior.Strict);
        autorizacao.Setup(a => a.ExigirConsultaExistencias()).Throws(new UnauthorizedAccessException());
        var service = new ConsultaExistenciasService(repository.Object, autorizacao.Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () =>
        {
            if (adjacentes) await service.ConsultarAdjacentesAsync(101);
            else await service.ConsultarAsync(101);
        });

        repository.VerifyNoOtherCalls();
        autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SemPermissaoRecusaAntesDeAcederAoRepositorio(bool adjacentes)
    {
        var repository = new Mock<IConsultaExistenciasRepository>(MockBehavior.Strict);
        var autorizacao = new Mock<IAutorizacao>(MockBehavior.Strict);
        autorizacao.Setup(a => a.ExigirConsultaExistencias()).Throws(new AcessoNegadoException("Sem permissão."));
        var service = new ConsultaExistenciasService(repository.Object, autorizacao.Object);

        await Assert.ThrowsAsync<AcessoNegadoException>(async () =>
        {
            if (adjacentes) await service.ConsultarAdjacentesAsync(101);
            else await service.ConsultarAsync(101);
        });

        repository.VerifyNoOtherCalls();
        autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
    }
}
