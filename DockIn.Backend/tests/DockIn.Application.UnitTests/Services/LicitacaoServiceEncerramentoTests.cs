using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace DockIn.Application.UnitTests.Services;

[Trait("Issue", "I037")]
[Trait("Area", "LIC")]
public sealed class LicitacaoServiceEncerramentoTests
{
    private const long GestorId = 5L;

    private static readonly DateTimeOffset Criacao = new(2026, 10, 20, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Agora = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Prazo = new(2026, 10, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ILicitacaoRepository> _repository = new();
    private readonly Mock<ITransacaoLicitacao> _transacao = new();
    private readonly Mock<IAutorizacao> _autorizacao = new();
    private readonly LicitacaoService _service;

    public LicitacaoServiceEncerramentoTests()
    {
        _repository.Setup(r => r.IniciarAsync()).ReturnsAsync(_transacao.Object);
        _transacao.Setup(t => t.GuardarAsync(It.IsAny<Licitacao>())).Returns(Task.CompletedTask);
        _transacao.Setup(t => t.ConfirmarAsync()).Returns(Task.CompletedTask);
        _transacao.Setup(t => t.DisposeAsync()).Returns(ValueTask.CompletedTask);
        _autorizacao.Setup(a => a.ExigirGestaoLicitacoes()).Returns(GestorId);

        _service = new LicitacaoService(_repository.Object, _autorizacao.Object, new RelogioFixo(Agora));
    }

    private static Licitacao CriarLicitacaoAberta(long id = 42L)
    {
        var licitacao = Licitacao.Criar(
            artigoId: 1L,
            unidadeArtigo: UnidadeMedida.Unidade,
            quantidadePretendida: 10m,
            criadaPorId: 1L,
            dataCriacao: Criacao,
            prazoSubmissao: Prazo);
        typeof(Licitacao).GetProperty(nameof(Licitacao.Id))!.SetValue(licitacao, id);
        return licitacao;
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3711")]
    public async Task EncerrarAsync_SemPermissao_LancaAcessoNegadoENaoAbreTransacao()
    {
        // Arrange
        _autorizacao
            .Setup(a => a.ExigirGestaoLicitacoes())
            .Throws(new AcessoNegadoException("A gestão de licitações exige GestorStock na Web."));
        var pedido = new EncerrarLicitacaoDto("Justificacao valida");

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<AcessoNegadoException>();
        _repository.Verify(r => r.IniciarAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3712")]
    public async Task EncerrarAsync_ComPedidoNulo_LancaArgumentNullException()
    {
        // Act
        var acao = () => _service.EncerrarAsync(42L, null!);

        // Assert
        await acao.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [Trait("TestCase", "TC-UT-LIC-3713")]
    public async Task EncerrarAsync_ComJustificacaoInvalida_LancaPedidoInvalidoException(string? justificacao)
    {
        // Arrange
        var pedido = new EncerrarLicitacaoDto(justificacao!);

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<PedidoInvalidoException>();
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("0")]
    [Trait("TestCase", "TC-UT-LIC-3714")]
    public async Task EncerrarAsync_ComPropostaIdInvalido_LancaPedidoInvalidoException(string propostaIdInvalida)
    {
        // Arrange
        var pedido = new EncerrarLicitacaoDto("Justificacao valida", propostaIdInvalida);

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<PedidoInvalidoException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3715")]
    public async Task EncerrarAsync_LicitacaoInexistente_LancaNotFoundException()
    {
        // Arrange
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(999L)).ReturnsAsync((Licitacao?)null);
        var pedido = new EncerrarLicitacaoDto("Justificacao valida");

        // Act
        var acao = () => _service.EncerrarAsync(999L, pedido);

        // Assert
        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3716")]
    public async Task EncerrarAsync_LicitacaoJaEncerrada_LancaLicitacaoEncerradaException()
    {
        // Arrange
        var licitacao = CriarLicitacaoAberta();
        licitacao.Encerrar(null, "Ja encerrada", 1L, Criacao.AddHours(1));
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42L)).ReturnsAsync(licitacao);
        var pedido = new EncerrarLicitacaoDto("Segunda tentativa");

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<LicitacaoEncerradaException>();
        _transacao.Verify(t => t.GuardarAsync(It.IsAny<Licitacao>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3717")]
    public async Task EncerrarAsync_PropostaInexistente_LancaNotFoundException()
    {
        // Arrange
        var licitacao = CriarLicitacaoAberta();
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42L)).ReturnsAsync(licitacao);
        _transacao.Setup(t => t.ObterPropostaAsync(101L)).ReturnsAsync((Proposta?)null);
        var pedido = new EncerrarLicitacaoDto("Adjudicacao", "101");

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3718")]
    public async Task EncerrarAsync_PropostaDeOutraLicitacao_LancaPedidoInvalidoException()
    {
        // Arrange
        var licitacao1 = CriarLicitacaoAberta(42L);
        var licitacao2 = CriarLicitacaoAberta(99L);
        var propostaDeOutra = licitacao2.ReceberProposta(10L, 500m, 5, Criacao.AddHours(1));
        typeof(Proposta).GetProperty(nameof(Proposta.Id))!.SetValue(propostaDeOutra, 101L);

        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42L)).ReturnsAsync(licitacao1);
        _transacao.Setup(t => t.ObterPropostaAsync(101L)).ReturnsAsync(propostaDeOutra);
        var pedido = new EncerrarLicitacaoDto("Adjudicacao", "101");

        // Act
        var acao = () => _service.EncerrarAsync(42L, pedido);

        // Assert
        await acao.Should().ThrowAsync<PedidoInvalidoException>();
        _transacao.Verify(t => t.GuardarAsync(It.IsAny<Licitacao>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3719")]
    public async Task EncerrarAsync_SemProposta_EncerraComSucesso()
    {
        // Arrange
        var licitacao = CriarLicitacaoAberta(42L);
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42L)).ReturnsAsync(licitacao);
        var pedido = new EncerrarLicitacaoDto("Concurso deserto sem vencedores");

        // Act
        var resultado = await _service.EncerrarAsync(42L, pedido);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Estado.Should().Be("Encerrado");
        resultado.EncerradaPorId.Should().Be("5");
        resultado.JustificacaoEncerramento.Should().Be("Concurso deserto sem vencedores");
        resultado.PropostaSelecionadaId.Should().BeNull();

        _transacao.Verify(t => t.GuardarAsync(licitacao), Times.Once);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3720")]
    public async Task EncerrarAsync_ComPropostaValida_EncerraComSucesso()
    {
        // Arrange
        var licitacao = CriarLicitacaoAberta(42L);
        var proposta = licitacao.ReceberProposta(10L, 300m, 3, Criacao.AddHours(1));
        typeof(Proposta).GetProperty(nameof(Proposta.Id))!.SetValue(proposta, 202L);

        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42L)).ReturnsAsync(licitacao);
        _transacao.Setup(t => t.ObterPropostaAsync(202L)).ReturnsAsync(proposta);
        var pedido = new EncerrarLicitacaoDto("Melhor proposta técnica e de preço", "202");

        // Act
        var resultado = await _service.EncerrarAsync(42L, pedido);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Estado.Should().Be("Encerrado");
        resultado.EncerradaPorId.Should().Be("5");
        resultado.JustificacaoEncerramento.Should().Be("Melhor proposta técnica e de preço");
        resultado.PropostaSelecionadaId.Should().Be("202");

        _transacao.Verify(t => t.GuardarAsync(licitacao), Times.Once);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3721")]
    public async Task ObterAsync_LicitacaoExistente_DevolveDados()
    {
        // Arrange
        var licitacao = CriarLicitacaoAberta(42L);
        _repository.Setup(r => r.ObterPorIdAsync(42L)).ReturnsAsync(licitacao);

        // Act
        var resultado = await _service.ObterAsync(42L);

        // Assert
        resultado.Id.Should().Be("42");
        resultado.Estado.Should().Be("Aberto");
        _autorizacao.Verify(a => a.ExigirGestaoLicitacoes(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3722")]
    public async Task ObterAsync_LicitacaoInexistente_LancaNotFoundException()
    {
        // Arrange
        _repository.Setup(r => r.ObterPorIdAsync(999L)).ReturnsAsync((Licitacao?)null);

        // Act
        var acao = () => _service.ObterAsync(999L);

        // Assert
        await acao.Should().ThrowAsync<NotFoundException>();
    }

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }
}
