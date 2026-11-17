using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

[Trait("Issue", "I036"), Trait("Area", "LIC")]
public sealed class ConsultaPropostasServiceTests
{
    private readonly Mock<IConsultaPropostasRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> _autorizacao = new(MockBehavior.Strict);
    private static readonly PropostaResultado Propria = new(101, 42, 9, 100m, 5,
        new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero), false);

    [Fact, Trait("TestCase", "TC-UT-LIC-3803")]
    public async Task ConsultarParticipacoesAsync_ComLicitador_UsaIdentidadeDaSessaoEPaginacao()
    {
        // Arrange
        var pagina = new Pagina<ParticipacaoLicitacaoResultado>([], 2, 10, 0);
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        _repository.Setup(r => r.ObterParticipacoesAsync(9, 2, 10)).ReturnsAsync(pagina);
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarParticipacoesAsync(2, 10);
        // Assert
        resultado.Should().BeSameAs(pagina);
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.Verify(r => r.ObterParticipacoesAsync(9, 2, 10), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3804")]
    public async Task ConsultarParticipacoesAsync_ComAutorizacaoRecusada_NaoConsultaRepository()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirLicitador()).Throws(new AcessoNegadoException("Acesso recusado."));
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        Func<Task> act = () => service.ConsultarParticipacoesAsync();
        // Assert
        await act.Should().ThrowAsync<AcessoNegadoException>();
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory, Trait("TestCase", "TC-UT-LIC-3805")]
    [InlineData(0, 30)]
    [InlineData(-1, 30)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task ConsultarParticipacoesAsync_ComPaginacaoInvalida_NaoConsultaRepository(int numero, int tamanho)
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        Func<Task> act = () => service.ConsultarParticipacoesAsync(numero, tamanho);
        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3801")]
    public async Task ConsultarParticipacaoAsync_ComId_UsaIdentidadeDaSessao()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        _repository.Setup(r => r.ObterParticipacaoPorIdAsync(42, 9))
            .ReturnsAsync((ParticipacaoLicitacaoResultado?)null);
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarParticipacaoAsync(42);
        // Assert
        resultado.Should().BeNull();
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.Verify(r => r.ObterParticipacaoPorIdAsync(42, 9), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory, Trait("TestCase", "TC-UT-LIC-3802")]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ConsultarParticipacaoAsync_ComIdInvalido_NaoConsultaRepository(long id)
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        Func<Task> act = () => service.ConsultarParticipacaoAsync(id);
        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3620")]
    public async Task ConsultarMinhasAsync_ComLicitador_FiltraPelaIdentidadeAutenticada()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        _repository.Setup(r => r.ObterDoLicitadorAsync(9)).ReturnsAsync(new[] { Propria });
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarMinhasAsync();
        // Assert
        resultado.Should().Equal(Propria);
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.Verify(r => r.ObterDoLicitadorAsync(9), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3621")]
    public async Task ConsultarMinhaAsync_ComPropostaAlheia_NaoDevolveDados()
    {
        // Arrange: a query exige ambos os IDs, impedindo carregar dados de B para A.
        _autorizacao.Setup(a => a.ExigirLicitador()).Returns(9);
        _repository.Setup(r => r.ObterDoLicitadorPorIdAsync(202, 9)).ReturnsAsync((PropostaResultado?)null);
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarMinhaAsync(202);
        // Assert
        resultado.Should().BeNull();
        _autorizacao.Verify(a => a.ExigirLicitador(), Times.Once);
        _repository.Verify(r => r.ObterDoLicitadorPorIdAsync(202, 9), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3622")]
    public async Task ConsultarRecebidasAsync_ComGestorDiferenteDoCriador_DevolveTodosOsParticipantes()
    {
        // Arrange: licitacao 42 criada por 7; gestor autenticado 8.
        var outra = Propria with { Id = 202, LicitadorId = 10 };
        _autorizacao.Setup(a => a.ExigirGestaoLicitacoes()).Returns(8);
        _repository.Setup(r => r.ObterRecebidasAsync(42)).ReturnsAsync(new[] { Propria, outra });
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        var resultado = await service.ConsultarRecebidasAsync(42);
        // Assert
        resultado.Should().Equal(Propria, outra);
        _autorizacao.Verify(a => a.ExigirGestaoLicitacoes(), Times.Once);
        _repository.Verify(r => r.ObterRecebidasAsync(42), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3623")]
    public async Task ConsultarRecebidasAsync_ComAutorizacaoRecusada_NaoConsultaRepository()
    {
        // Arrange
        _autorizacao.Setup(a => a.ExigirGestaoLicitacoes())
            .Throws(new UnauthorizedAccessException());
        var service = new ConsultaPropostasService(_repository.Object, _autorizacao.Object);
        // Act
        Func<Task> act = () => service.ConsultarRecebidasAsync(42);
        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _repository.VerifyNoOtherCalls();
    }
}
