using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using Moq;

namespace DockIn.Application.UnitTests.Unitarios;

public sealed class ConsultaExistenciasAutorizacaoTests
{
    private readonly Mock<IAutorizacao> _autorizacao;
    private readonly Mock<IConsultaInventario> _repository;
    private readonly Mock<TimeProvider> _timeProvider;
    private readonly ConsultaExistenciasService _service;

    public ConsultaExistenciasAutorizacaoTests()
    {
        _repository = new Mock<IConsultaInventario>(MockBehavior.Strict);
        _autorizacao = new Mock<IAutorizacao>(MockBehavior.Strict);
        _timeProvider = new Mock<TimeProvider>(MockBehavior.Strict);

        _service = new ConsultaExistenciasService(_repository.Object, _autorizacao.Object, _timeProvider.Object);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-004")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_SemSessao_LancaUnauthorizedAccessException()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaExistencias())
            .Throws(new UnauthorizedAccessException());

        // Act
        Func<Task> consultar = () => _service.ConsultarAsync(101);

        // Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(consultar);
        _autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-005")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_SemSessao_LancaUnauthorizedAccessException()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaExistencias())
            .Throws(new UnauthorizedAccessException());

        // Act
        Func<Task> consultar = () => _service.ConsultarAdjacentesAsync(101);

        // Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(consultar);
        _autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-006")]
    [Trait("Area", "STK")]
    public async Task ConsultarAsync_SemPermissao_LancaAcessoNegadoException()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaExistencias())
            .Throws(new AcessoNegadoException("Sem permissão."));

        // Act
        var consultar = () => _service.ConsultarAsync(101);

        // Assert
        await Assert.ThrowsAsync<AcessoNegadoException>(consultar);
        _autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-007")]
    [Trait("Area", "STK")]
    public async Task ConsultarAdjacentesAsync_SemPermissao_LancaAcessoNegadoException()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaExistencias())
            .Throws(new AcessoNegadoException("Sem permissão."));

        // Act
        Func<Task> consultar = () => _service.ConsultarAdjacentesAsync(101);

        // Assert
        await Assert.ThrowsAsync<AcessoNegadoException>(consultar);
        _autorizacao.Verify(a => a.ExigirConsultaExistencias(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }
}