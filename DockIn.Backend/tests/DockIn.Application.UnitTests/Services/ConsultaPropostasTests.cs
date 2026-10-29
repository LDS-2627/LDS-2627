using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Services;

[Trait("Issue", "I036"), Trait("Area", "LIC")]
public sealed class ConsultaPropostasTests
{
    private readonly Mock<IConsultaPropostasRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> _autorizacao = new(MockBehavior.Strict);
    private static readonly IdentidadeUtilizador Licitador = new(9, Perfil.Licitador, Plataforma.Web);
    private static readonly PropostaResultado Propria = new(101, 42, 9, 100m, 5,
        new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero), false);

    [Fact, Trait("TestCase", "TC-UT-LIC-3620")]
    public async Task ConsultarMinhasAsync_ComLicitador_FiltraPelaIdentidadeAutenticada()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaPropostasPropriasAsync(Licitador)).Returns(Task.CompletedTask);
        _repository.Setup(r => r.ObterDoLicitadorAsync(9)).ReturnsAsync(new[] { Propria });
        var service = new ConsultaPropostas(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarMinhasAsync(Licitador);
        // Assert
        resultado.Should().Equal(Propria);
        _autorizacao.Verify(a => a.ExigirConsultaPropostasPropriasAsync(Licitador), Times.Once);
        _repository.Verify(r => r.ObterDoLicitadorAsync(9), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3621")]
    public async Task ConsultarMinhaAsync_ComPropostaAlheia_NaoDevolveDados()
    {
        // Arrange: a query exige ambos os IDs, impedindo carregar dados de B para A.
        _autorizacao.Setup(a => a.ExigirConsultaPropostasPropriasAsync(Licitador)).Returns(Task.CompletedTask);
        _repository.Setup(r => r.ObterDoLicitadorPorIdAsync(202, 9)).ReturnsAsync((PropostaResultado?)null);
        var service = new ConsultaPropostas(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarMinhaAsync(202, Licitador);
        // Assert
        resultado.Should().BeNull();
        _autorizacao.Verify(a => a.ExigirConsultaPropostasPropriasAsync(Licitador), Times.Once);
        _repository.Verify(r => r.ObterDoLicitadorPorIdAsync(202, 9), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3622")]
    public async Task ConsultarRecebidasAsync_ComGestorDiferenteDoCriador_DevolveTodosOsParticipantes()
    {
        // Arrange: licitacao 42 criada por 7; gestor autenticado 8.
        var gestor = new IdentidadeUtilizador(8, Perfil.GestorStock, Plataforma.Web);
        var outra = Propria with { Id = 202, LicitadorId = 10 };
        _autorizacao.Setup(a => a.ExigirConsultaPropostasRecebidasAsync(gestor, 42)).Returns(Task.CompletedTask);
        _repository.Setup(r => r.ObterRecebidasAsync(42)).ReturnsAsync(new[] { Propria, outra });
        var service = new ConsultaPropostas(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarRecebidasAsync(42, gestor);
        // Assert
        resultado.Should().Equal(Propria, outra);
        _autorizacao.Verify(a => a.ExigirConsultaPropostasRecebidasAsync(gestor, 42), Times.Once);
        _repository.Verify(r => r.ObterRecebidasAsync(42), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3623")]
    public async Task ConsultarRecebidasAsync_ComAutorizacaoRecusada_NaoConsultaRepository()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirConsultaPropostasRecebidasAsync(Licitador, 42))
            .ThrowsAsync(new UnauthorizedAccessException());
        var service = new ConsultaPropostas(_repository.Object, _autorizacao.Object);
        // Act
        Func<Task> act = () => service.ConsultarRecebidasAsync(42, Licitador);
        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _repository.VerifyNoOtherCalls();
    }
}
