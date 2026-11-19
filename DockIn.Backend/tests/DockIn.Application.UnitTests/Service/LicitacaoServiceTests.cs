using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public sealed class LicitacaoServiceTests
{
    private static readonly DateTimeOffset Agora =
        new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<ILicitacaoRepository> _repository = new();
    private readonly Mock<ITransacaoLicitacao> _transacao = new();

    private readonly Mock<IAutorizacao> _autorizacao = new();

    private readonly LicitacaoService _service;

    public LicitacaoServiceTests()
    {
        _autorizacao.Setup(a => a.ExigirGestaoLicitacoes()).Returns(7);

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
            _autorizacao.Object,
            new RelogioFixo(Agora));
    }

    [Trait("TestCase", "TC-UT-LIC-46018")]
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

        var pedido = new CriarLicitacaoDTO(5, 12.500m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        var resposta = await _service.CriarAsync(pedido);

        operacoes.Should().Equal(new[] { "guardar", "confirmar", "terminar" });

        _transacao.Verify(transacao => transacao.GuardarAsync(
            It.Is<Licitacao>(licitacao =>
                licitacao.ArtigoId == 5 &&
                licitacao.QuantidadePretendida == 12.500m &&
                licitacao.CriadaPorId == 7 &&
                licitacao.DataCriacao == Agora &&
                licitacao.PrazoSubmissao == Agora.AddDays(1) &&
                licitacao.Estado == EstadoLicitacao.Aberto)),
            Times.Once);

        resposta.Id.Should().Be(42L);
        resposta.ArtigoId.Should().Be(5L);
        resposta.QuantidadePretendida.Should().Be(12.500m);
        resposta.CriadaPorId.Should().Be(7L);
        resposta.DataCriacao.Should().Be(Agora);
        resposta.PrazoSubmissao.Should().Be(Agora.AddDays(1));
        resposta.Estado.Should().Be(EstadoLicitacao.Aberto);
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-3510"), Trait("Area", "LIC")]
    public async Task CriarAsync_QuandoAutorizacaoRecusaSessao_NaoIniciaTransacao()
    {
        // Arrange
        _autorizacao
            .Setup(autorizacao => autorizacao.ExigirGestaoLicitacoes())
            .Throws(new AcessoNegadoException("A gestão de licitações exige GestorStock na Web."));
        var pedido = new CriarLicitacaoDTO(5, 1m, Agora.AddDays(1));

        // Act
        Func<Task> act = () => _service.CriarAsync(pedido);

        // Assert
        await act.Should().ThrowAsync<AcessoNegadoException>();
        _repository.Verify(repository => repository.IniciarAsync(), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LIC-46016")]
    [Fact]
    public async Task CriarAsync_ComArtigoInexistente_NaoGravaNemConfirma()
    {
        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ReturnsAsync((Artigo?)null);

        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        await FluentActions.Awaiting(() =>
            _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<KeyNotFoundException>();

        VerificarRejeicaoSemGravacao();
    }

    [Trait("TestCase", "TC-UT-LIC-46015")]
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

        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        await FluentActions.Awaiting(() =>
            _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        VerificarRejeicaoSemGravacao();
    }

    [Trait("TestCase", "TC-UT-LIC-46014")]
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

        var pedido = new CriarLicitacaoDTO(
            5, decimal.Parse(quantidade, CultureInfo.InvariantCulture), DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        await FluentActions.Awaiting(() =>
            _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        VerificarRejeicaoSemGravacao();
    }

    [Trait("TestCase", "TC-UT-LIC-46013")]
    [Theory]
    [InlineData("2026-10-20T11:59:59Z")]
    [InlineData("2026-10-20T12:00:00Z")]
    public async Task CriarAsync_ComPrazoPassadoOuIgualAoAtual_NaoGrava(
        string prazo)
    {
        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse(prazo, CultureInfo.InvariantCulture));

        await FluentActions.Awaiting(() =>
            _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<PedidoInvalidoException>();

        VerificarRejeicaoSemGravacao();
    }

    [Trait("TestCase", "TC-UT-LIC-46012")]
    [Fact]
    public async Task CriarAsync_ComPrazoUmSegundoDepois_Confirma()
    {
        var pedido = new CriarLicitacaoDTO(5, 0.001m, DateTimeOffset.Parse("2026-10-20T12:00:01Z", CultureInfo.InvariantCulture));

        var resposta = await _service.CriarAsync(pedido);

        resposta.QuantidadePretendida.Should().Be(0.001m);
        resposta.PrazoSubmissao.Should().Be(Agora.AddSeconds(1));

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Once);
    }

    [Trait("TestCase", "TC-UT-LIC-46011")]
    [Fact]
    public async Task CriarAsync_ComFalhaNaConsulta_PropagaErroETerminaTransacao()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na consulta.");

        _transacao
            .Setup(transacao => transacao.ObterArtigoAsync(5))
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        var erro = (await FluentActions.Awaiting(() => _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        VerificarRejeicaoSemGravacao();
    }

    [Trait("TestCase", "TC-UT-LIC-46010")]
    [Fact]
    public async Task CriarAsync_ComFalhaNaGravacao_NaoConfirma()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na gravação.");

        _transacao
            .Setup(transacao => transacao.GuardarAsync(
                It.IsAny<Licitacao>()))
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        var erro = (await FluentActions.Awaiting(() => _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

        _transacao.Verify(
            transacao => transacao.ConfirmarAsync(),
            Times.Never);

        _transacao.Verify(
            transacao => transacao.DisposeAsync(),
            Times.Once);
    }

    [Trait("TestCase", "TC-UT-LIC-46009")]
    [Fact]
    public async Task CriarAsync_ComFalhaNaConfirmacao_NaoDevolveSucesso()
    {
        var falha = new InvalidOperationException(
            "Falha simulada na confirmação.");

        _transacao
            .Setup(transacao => transacao.ConfirmarAsync())
            .ThrowsAsync(falha);

        var pedido = new CriarLicitacaoDTO(5, 1m, DateTimeOffset.Parse("2026-10-21T12:00:00Z", CultureInfo.InvariantCulture));

        var erro = (await FluentActions.Awaiting(() => _service.CriarAsync(pedido)).Should().ThrowExactlyAsync<InvalidOperationException>()).Which;

        erro.Should().BeSameAs(falha);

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

    [Theory, Trait("TestCase", "TC-UT-LIC-9802"), Trait("Area", "LIC")]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(100)]
    public async Task ConsultarHistoricoAsync_ComTamanhoDentroDosLimites_ConsultaApenasLicitacoesEncerradas(int tamanho)
    {
        // Arrange
        var esperada = new Pagina<LicitacaoPublica>([], 1, tamanho, 0);
        _repository
            .Setup(r => r.HistoricoLicitacoes(EstadoLicitacao.Encerrado, 1, tamanho))
            .ReturnsAsync(esperada);

        // Act
        var resultado = await _service.ConsultarHistoricoAsync(new FiltrarHistoricoConsultas(1, tamanho));

        // Assert
        resultado.Should().BeSameAs(esperada);
        _repository.Verify(r => r.HistoricoLicitacoes(EstadoLicitacao.Encerrado, 1, tamanho), Times.Once);
    }

    [Theory, Trait("TestCase", "TC-UT-LIC-9803"), Trait("Area", "LIC")]
    [InlineData(0, 30)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task ConsultarHistoricoAsync_ComPaginacaoForaDosLimites_RecusaSemConsultar(int pagina, int tamanho)
    {
        // Arrange
        var filtro = new FiltrarHistoricoConsultas(pagina, tamanho);

        // Act
        Func<Task> act = () => _service.ConsultarHistoricoAsync(filtro);

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        _repository.Verify(
            r => r.HistoricoLicitacoes(It.IsAny<EstadoLicitacao>(), It.IsAny<int>(), It.IsAny<int>()),
            Times.Never);
    }

    [Fact, Trait("TestCase", "TC-UT-LIC-9801"), Trait("Area", "LIC")]
    public async Task EncerrarAsync_ComLicitacaoEncerrada_LancaConflitoAplicacionalSemGravar()
    {
        // Arrange
        var licitacao = Licitacao.Criar(5, UnidadeMedida.Quilograma, 10m, 7, Agora, Agora.AddDays(1));
        licitacao.Encerrar(null, "Encerrada sem seleção.", 7, Agora.AddHours(1));
        _transacao.Setup(t => t.ObterLicitacaoComBloqueioAsync(42)).ReturnsAsync(licitacao);

        // Act
        Func<Task> act = () => _service.EncerrarAsync(42, new("Encerrar novamente."));

        // Assert
        (await act.Should().ThrowAsync<ConflitoException>()).Which.Codigo.Should().Be("LICITACAO_ENCERRADA");
        _transacao.Verify(t => t.GuardarAsync(It.IsAny<Licitacao>()), Times.Never);
        _transacao.Verify(t => t.ConfirmarAsync(), Times.Never);
    }
}