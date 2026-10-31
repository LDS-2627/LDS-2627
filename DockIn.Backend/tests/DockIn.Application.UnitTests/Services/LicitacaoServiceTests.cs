using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Moq;

namespace DockIn.Application.UnitTests.Services;

public sealed class LicitacaoServiceTests
{
    private static readonly DateTimeOffset Agora =
        new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ILicitacaoRepository> _repository = new();
    private readonly Mock<ITransacaoLicitacao> _transacao = new();

    private readonly LicitacaoService _service;

    public LicitacaoServiceTests()
    {
        _repository
            .Setup(repository => repository.IniciarAsync())
            .ReturnsAsync(_transacao.Object);

        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ReturnsAsync(Artigo.Criar(
                "Farinha",
                null,
                UnidadeMedida.Quilograma,
                false,
                0m));

        _transacao
            .Setup(transacao => transacao.GuardarAsync(
                It.IsAny<Licitacao>()))
            .Returns(Task.CompletedTask);

        _transacao
            .Setup(transacao => transacao.ConfirmarAsync())
            .Returns(Task.CompletedTask);

        _transacao
            .Setup(transacao => transacao.DisposeAsync())
            .Returns(ValueTask.CompletedTask);

        _service = new LicitacaoService(
            _repository.Object,
            new Mock<IAutorizacao>().Object,
            new RelogioFixo(Agora));
    }

    [Fact]
    public async Task CriarAsync_ComPedidoValido_GuardaConfirmaEDevolveDados()
    {
        var operacoes = new List<string>();

        _transacao
            .Setup(transacao => transacao.GuardarAsync(
                It.IsAny<Licitacao>()))
            .Callback<Licitacao>(licitacao =>
            {
                operacoes.Add("guardar");

                var propriedadeId = typeof(Licitacao).GetProperty(
                    nameof(Licitacao.Id))
                    ?? throw new InvalidOperationException(
                        "A propriedade Id de Licitacao não foi encontrada.");

                propriedadeId.SetValue(licitacao, 42L);
            })
            .Returns(Task.CompletedTask);

        _transacao
            .Setup(transacao => transacao.ConfirmarAsync())
            .Callback(() => operacoes.Add("confirmar"))
            .Returns(Task.CompletedTask);

        _transacao
            .Setup(transacao => transacao.DisposeAsync())
            .Callback(() => operacoes.Add("terminar"))
            .Returns(ValueTask.CompletedTask);

        var pedido = new CriarLicitacaoDto(
            "5",
            "12.500",
            "2026-10-21T12:00:00Z");

        var resposta = await _service.CriarAsync(pedido, 7);

        Assert.Equal(
            new[] { "guardar", "confirmar", "terminar" },
            operacoes);

        _transacao.Verify(transacao => transacao.GuardarAsync(
            It.Is<Licitacao>(licitacao =>
                licitacao.ArtigoId == 5 &&
                licitacao.QuantidadePretendida == 12.500m &&
                licitacao.CriadaPorId == 7 &&
                licitacao.DataCriacao == Agora &&
                licitacao.PrazoSubmissao == Agora.AddDays(1) &&
                licitacao.Estado == EstadoLicitacao.Aberto)),
            Times.Once);

        Assert.Equal("42", resposta.Id);
        Assert.Equal("5", resposta.ArtigoId);
        Assert.Equal("12.5", resposta.QuantidadePretendida);
        Assert.Equal("7", resposta.CriadaPorId);
        Assert.Equal(
            "2026-10-20T12:00:00.0000000Z",
            resposta.DataCriacao);
        Assert.Equal(
            "2026-10-21T12:00:00.0000000Z",
            resposta.PrazoSubmissao);
        Assert.Equal("Aberto", resposta.Estado);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CriarAsync_ComAutorInvalido_NaoIniciaTransacao(
        long criadaPorId)
    {
        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.CriarAsync(pedido, criadaPorId));

        _repository.Verify(
            repository => repository.IniciarAsync(),
            Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    public async Task CriarAsync_ComArtigoIdInvalido_NaoIniciaTransacao(
        string? artigoId)
    {
        var pedido = new CriarLicitacaoDto(
            artigoId, "1", "2026-10-21T12:00:00Z");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CriarAsync(pedido, 7));

        _repository.Verify(
            repository => repository.IniciarAsync(),
            Times.Never);
    }

    [Theory]
    [InlineData("1,5", "2026-10-21T12:00:00Z")]
    [InlineData("1", "amanhã")]
    public async Task CriarAsync_ComFormatoInvalido_NaoIniciaTransacao(
        string quantidade,
        string prazo)
    {
        var pedido = new CriarLicitacaoDto(
            "5", quantidade, prazo);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _service.CriarAsync(pedido, 7));

        _repository.Verify(
            repository => repository.IniciarAsync(),
            Times.Never);
    }

    [Fact]
    public async Task CriarAsync_ComArtigoInexistente_NaoGravaNemConfirma()
    {
        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ReturnsAsync((Artigo?)null);

        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _service.CriarAsync(pedido, 7));

        VerificarRejeicaoSemGravacao();
    }

    [Fact]
    public async Task CriarAsync_ComArtigoInativo_NaoGravaNemConfirma()
    {
        var artigo = Artigo.Criar(
            "Farinha",
            null,
            UnidadeMedida.Quilograma,
            false,
            0m);

        artigo.Desativar();

        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ReturnsAsync(artigo);

        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _service.CriarAsync(pedido, 7));

        VerificarRejeicaoSemGravacao();
    }

    [Theory]
    [InlineData(UnidadeMedida.Quilograma, "0")]
    [InlineData(UnidadeMedida.Quilograma, "1000000000000000")]
    [InlineData(UnidadeMedida.Unidade, "1.5")]
    [InlineData(UnidadeMedida.Caixa, "2.25")]
    public async Task CriarAsync_ComQuantidadeInvalida_NaoGravaNemConfirma(
        UnidadeMedida unidade,
        string quantidade)
    {
        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ReturnsAsync(Artigo.Criar(
                "Artigo de teste",
                null,
                unidade,
                false,
                0m));

        var pedido = new CriarLicitacaoDto(
            "5", quantidade, "2026-10-21T12:00:00Z");

        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _service.CriarAsync(pedido, 7));

        VerificarRejeicaoSemGravacao();
    }

    [Theory]
    [InlineData("2026-10-20T11:59:59Z")]
    [InlineData("2026-10-20T12:00:00Z")]
    public async Task CriarAsync_ComPrazoPassadoOuIgualAoAtual_NaoGrava(
        string prazo)
    {
        var pedido = new CriarLicitacaoDto("5", "1", prazo);

        await Assert.ThrowsAsync<PedidoInvalidoException>(() =>
            _service.CriarAsync(pedido, 7));

        VerificarRejeicaoSemGravacao();
    }

    [Fact]
    public async Task CriarAsync_ComPrazoUmSegundoDepois_Confirma()
    {
        var pedido = new CriarLicitacaoDto(
            "5", "0.001", "2026-10-20T12:00:01Z");

        var resposta = await _service.CriarAsync(pedido, 7);

        Assert.Equal("0.001", resposta.QuantidadePretendida);
        Assert.Equal(
            "2026-10-20T12:00:01.0000000Z",
            resposta.PrazoSubmissao);

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Once);
    }

    [Fact]
    public async Task CriarAsync_ComFalhaNaConsulta_PropagaErroETerminaTransacao()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na consulta.");

        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CriarAsync(pedido, 7));

        Assert.Same(falha, erro);

        VerificarRejeicaoSemGravacao();
    }

    [Fact]
    public async Task CriarAsync_ComFalhaNaGravacao_NaoConfirma()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na gravação.");

        _transacao
            .Setup(transacao => transacao.GuardarAsync(
                It.IsAny<Licitacao>()))
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CriarAsync(pedido, 7));

        Assert.Same(falha, erro);

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Never);

        _transacao.Verify(
            transacao => transacao.DisposeAsync(),
            Times.Once);
    }

    [Fact]
    public async Task CriarAsync_ComFalhaNaConfirmacao_NaoDevolveSucesso()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na confirmação.");

        _transacao
            .Setup(transacao => transacao.ConfirmarAsync())
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDto(
            "5", "1", "2026-10-21T12:00:00Z");

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CriarAsync(pedido, 7));

        Assert.Same(falha, erro);

        _transacao.Verify(
            transacao => transacao.GuardarAsync(It.IsAny<Licitacao>()),
            Times.Once);

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Once);

        _transacao.Verify(
            transacao => transacao.DisposeAsync(),
            Times.Once);
    }

    private void VerificarRejeicaoSemGravacao()
    {
        _transacao.Verify(
            transacao => transacao.GuardarAsync(It.IsAny<Licitacao>()),
            Times.Never);

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Never);

        _transacao.Verify(
            transacao => transacao.DisposeAsync(),
            Times.Once);
    }

    private sealed class RelogioFixo : TimeProvider
    {
        private readonly DateTimeOffset _agora;

        public RelogioFixo(DateTimeOffset agora)
        {
            _agora = agora;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _agora;
        }
    }
}