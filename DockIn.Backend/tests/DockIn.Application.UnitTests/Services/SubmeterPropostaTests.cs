using Application.Tests;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Services;

[Trait("Issue", "I036"), Trait("Area", "LIC")]
public sealed class SubmeterPropostaTests
{
    private static readonly DateTimeOffset Prazo = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly Mock<ILicitacaoRepository> _repository = new(MockBehavior.Strict);
    private readonly Mock<ITransacaoLicitacao> _transacao = new(MockBehavior.Strict);
    private readonly Mock<IAutorizacao> _autorizacao = new(MockBehavior.Strict);
    private readonly IdentidadeUtilizador _identidade = new(9, Perfil.Licitador, Plataforma.Web);

    private SubmeterProposta CriarServico(DateTimeOffset agora, EstadoLicitacao estado = EstadoLicitacao.Aberto)
    {
        var licitacao = Licitacao.Criar(5, UnidadeMedida.Quilograma, 10m, 7,
            Prazo.AddDays(-1), Prazo).ComId(42).Com(nameof(Licitacao.Estado), estado);
        _autorizacao.Setup(a => a.ExigirAsync(_identidade, OperacaoAutorizada.SubmeterProposta, 42))
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.IniciarAsync()).ReturnsAsync(_transacao.Object);
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42)).ReturnsAsync(licitacao);
        _transacao.Setup(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>())).Returns(Task.CompletedTask);
        _transacao.Setup(t => t.ConfirmarAsync()).Returns(Task.CompletedTask);
        _transacao.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);
        return new SubmeterProposta(_repository.Object, _autorizacao.Object, new RelogioFixo(agora));
    }

    [Theory, InlineData(-1L), InlineData(-10000000L)]
    [Trait("TestCase", "TC-UT-LIC-3610")]
    public async Task ExecutarAsync_ImediatamenteAntesDoPrazo_GravaComIdentidadeEInstanteDoServidor(long ticks)
    {
        // Arrange
        var agora = Prazo.AddTicks(ticks);
        var service = CriarServico(agora);
        var pedido = new SubmeterPropostaPedido(42, 4850.00m, 15);
        // Act
        var resposta = await service.ExecutarAsync(pedido, _identidade);
        // Assert
        _autorizacao.Verify(a => a.ExigirAsync(_identidade, OperacaoAutorizada.SubmeterProposta, 42), Times.Once);
        _transacao.Verify(t => t.AdicionarPropostaAsync(It.Is<Proposta>(p =>
            p.LicitacaoId == 42 && p.LicitadorId == 9 && p.ValorTotal == 4850m &&
            p.PrazoEntregaDias == 15 && p.DataSubmissao == agora)), Times.Once);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Once);
        _transacao.Verify(t => t.DisposeAsync(), Times.Once);
        resposta.LicitadorId.Should().Be(9);
        resposta.DataSubmissao.Should().Be(agora);
    }

    [Theory, InlineData(0L), InlineData(1L), InlineData(10000000L)]
    [Trait("TestCase", "TC-UT-LIC-3611")]
    public async Task ExecutarAsync_NoPrazoOuDepois_NaoGravaNemConfirma(long ticks)
    {
        // Arrange
        var service = CriarServico(Prazo.AddTicks(ticks));
        // Act
        Func<Task> act = () => service.ExecutarAsync(new SubmeterPropostaPedido(42, 1m, 1), _identidade);
        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        VerificarSemGravacao();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3612")]
    public async Task ExecutarAsync_ComEstadoEncerrado_NaoGravaNemConfirma()
    {
        // Arrange
        var service = CriarServico(Prazo.AddMinutes(-1), EstadoLicitacao.Encerrado);
        // Act
        Func<Task> act = () => service.ExecutarAsync(new SubmeterPropostaPedido(42, 1m, 1), _identidade);
        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        VerificarSemGravacao();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3613")]
    public async Task ExecutarAsync_ComAutorizacaoRecusada_NaoAbreTransacao()
    {
        // Arrange
        var service = CriarServico(Prazo.AddMinutes(-1));
        _autorizacao.Setup(a => a.ExigirAsync(_identidade, OperacaoAutorizada.SubmeterProposta, 42))
            .ThrowsAsync(new UnauthorizedAccessException());
        // Act
        Func<Task> act = () => service.ExecutarAsync(new SubmeterPropostaPedido(42, 1m, 1), _identidade);
        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _repository.Verify(r => r.IniciarAsync(), Times.Never);
        VerificarSemGravacao();
    }

    public static TheoryData<decimal, int> PedidosInvalidos => new()
    {
        { 0m, 1 }, { -1m, 1 }, { 0.001m, 1 }, { 1000000000000000m, 1 },
        { 1m, 0 }, { 1m, -1 }
    };

    [Theory, MemberData(nameof(PedidosInvalidos))]
    [Trait("TestCase", "TC-UT-LIC-3614")]
    public async Task ExecutarAsync_ComDadosInvalidos_NaoGravaNemConfirma(decimal valor, int dias)
    {
        // Arrange
        var service = CriarServico(Prazo.AddMinutes(-1));
        // Act
        Func<Task> act = () => service.ExecutarAsync(new SubmeterPropostaPedido(42, valor, dias), _identidade);
        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
        VerificarSemGravacao();
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3615")]
    public async Task ExecutarAsync_ComFalhaNaGravacao_NaoConfirmaETerminaTransacao()
    {
        // Arrange
        var service = CriarServico(Prazo.AddMinutes(-1));
        var erro = new InvalidOperationException("Falha de persistencia");
        _transacao.Setup(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>())).ThrowsAsync(erro);
        // Act
        Func<Task> act = () => service.ExecutarAsync(new SubmeterPropostaPedido(42, 1m, 1), _identidade);
        // Assert
        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(erro);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Never);
        _transacao.Verify(t => t.DisposeAsync(), Times.Once);
    }

    private void VerificarSemGravacao()
    {
        _transacao.Verify(t => t.AdicionarPropostaAsync(It.IsAny<Proposta>()), Times.Never);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Never);
    }

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }
}
