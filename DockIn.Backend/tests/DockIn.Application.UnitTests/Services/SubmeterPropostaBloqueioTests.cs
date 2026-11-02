using Application.Tests;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Services;

[Trait("Issue", "I036")]
[Trait("Area", "LIC")]
public sealed class SubmeterPropostaBloqueioTests
{
    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3616")]
    public async Task ExecutarAsync_PrazoTerminaEnquantoAguardaBloqueio_RecusaSemGravar()
    {
        // Arrange
        var prazo = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        var relogio = new Relogio { Agora = prazo.AddTicks(-1) };
        var licitacao = Licitacao.Criar(1, UnidadeMedida.Unidade, 1, 7, prazo.AddDays(-1), prazo).ComId(42);
        var identidade = new IdentidadeUtilizador(9, Perfil.Licitador, Plataforma.Web);
        var autorizacao = new Mock<IAutorizacao>();
        var transacao = new Mock<ITransacaoLicitacao>(MockBehavior.Strict);

        transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42)).Returns(() =>
        {
            relogio.Agora = prazo;
            return Task.FromResult<Licitacao?>(licitacao);
        });

        transacao.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var repo = new Mock<ILicitacaoRepository>();

        repo.Setup(r => r.IniciarAsync()).ReturnsAsync(transacao.Object);

        var service = new SubmeterProposta(repo.Object, autorizacao.Object, relogio);

        // Act
        Func<Task> act = () => service.ExecutarAsync(new(42, 1m, 1), identidade);

        // Assert
        await act.Should().ThrowExactlyAsync<PrazoSubmissaoTerminadoException>();

        transacao.Verify(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>()), Times.Never);
        transacao.Verify(t => t.ConfirmarAsync(), Times.Never);
        transacao.Verify(t => t.DisposeAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3617")]
    public async Task ExecutarAsync_LicitacaoInexistente_LibertaTransacaoSemGravar()
    {
        // Arrange
        var transacao = new Mock<ITransacaoLicitacao>(MockBehavior.Strict);

        transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42)).ReturnsAsync((Licitacao?)null);
        transacao.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var repo = new Mock<ILicitacaoRepository>();

        repo.Setup(r => r.IniciarAsync()).ReturnsAsync(transacao.Object);

        var service = new SubmeterProposta(repo.Object, Mock.Of<IAutorizacao>(), TimeProvider.System);

        // Act
        Func<Task> act = () => service.ExecutarAsync(new(42, 1m, 1),
            new(9, Perfil.Licitador, Plataforma.Web));

        // Assert
        await act.Should().ThrowExactlyAsync<NotFoundException>();

        transacao.Verify(t => t.DisposeAsync(), Times.Once);
        transacao.Verify(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>()), Times.Never);
    }

    private sealed class Relogio : TimeProvider
    {
        public DateTimeOffset Agora { get; set; }
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
