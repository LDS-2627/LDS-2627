using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DockIn.Application.UnitTests.Service;

public sealed class LicitacaoConsultaServiceTests
{
    private readonly Mock<ILicitacaoRepository> _repository = new(MockBehavior.Strict);

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3501")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public void LicitacaoService_ComRepositoryNulo_DeveLancarArgumentNullException()
    {
        // Arrange
        ILicitacaoRepository repository = null!;
        // Act
        Action executar = () => _ = new LicitacaoService(repository, new Mock<IAutorizacao>().Object);
        // Assert
        executar.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 30)]
    [InlineData(2, 30)]
    [InlineData(1, 100)]
    [Trait("TestCase", "TC-UT-LIC-3502")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComPaginacaoValida_DeveDevolverPaginaDoRepository(
        int numeroPagina, int tamanhoPagina)
    {
        // Arrange
        var esperado = new Pagina<LicitacaoPublica>([CriarResultado()], numeroPagina, tamanhoPagina, 1);

        _repository.Setup(r => r.ConsultarAbertasAsync(numeroPagina, tamanhoPagina)).ReturnsAsync(esperado);

        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act

        var resultado = await service.ConsultarAbertasAsync(numeroPagina, tamanhoPagina);
        // Assert

        resultado.Should().BeEquivalentTo(esperado);

        _repository.Verify(r => r.ConsultarAbertasAsync(numeroPagina, tamanhoPagina), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [Trait("TestCase", "TC-UT-LIC-3503")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComPaginaInferiorAUm_DeveRecusarSemConsultarRepository(int pagina)
    {
        // Arrange
        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act
        Func<Task> executar = () => service.ConsultarAbertasAsync(pagina, 30);

        // Assert
        await executar.Should().ThrowAsync<ArgumentException>();

        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(int.MaxValue)]
    [Trait("TestCase", "TC-UT-LIC-3504")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComTamanhoForaDosLimites_DeveRecusarSemConsultarRepository(int tamanho)
    {
        // Arrange
        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act
        Func<Task> executar = () => service.ConsultarAbertasAsync(1, tamanho);

        // Assert
        await executar.Should().ThrowAsync<ArgumentException>();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3505")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_SemResultados_DeveDevolverPaginaVazia()
    {
        // Arrange
        _repository.Setup(r => r.ConsultarAbertasAsync(1, 30))
            .ReturnsAsync(new Pagina<LicitacaoPublica>([], 1, 30, 0));

        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);
        // Act

        var resultado = await service.ConsultarAbertasAsync();
        // Assert

        resultado.Itens.Should().BeEmpty();
        resultado.Total.Should().Be(0L);
        resultado.NumeroPagina.Should().Be(1);
        resultado.TamanhoPagina.Should().Be(30);

        _repository.Verify(r => r.ConsultarAbertasAsync(1, 30), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(42L)]
    [InlineData(long.MaxValue)]
    [Trait("TestCase", "TC-UT-LIC-3506")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_ComIdPositivo_DeveDevolverResultadoDoRepository(long id)
    {
        // Arrange
        var esperado = CriarResultado() with
        {
            Id = id
        };

        _repository.Setup(r => r.ObterAbertaAsync(id)).ReturnsAsync(esperado);

        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);
        // Act

        var resultado = await service.ObterAbertaAsync(id);
        // Assert

        resultado.Should().BeEquivalentTo(esperado);
        _repository.Verify(r => r.ObterAbertaAsync(id), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    [Trait("TestCase", "TC-UT-LIC-3507")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_ComIdNaoPositivo_DeveRecusarSemConsultarRepository(long id)
    {
        // Arrange
        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);
        // Act

        Func<Task> executar = () => service.ObterAbertaAsync(id);
        // Assert

        await executar.Should().ThrowAsync<ArgumentException>();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3508")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_SemLicitacaoAbertaCorrespondente_DeveLancarKeyNotFoundException()
    {
        // Arrange
        _repository.Setup(r => r.ObterAbertaAsync(42)).ReturnsAsync((LicitacaoPublica?)null);

        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act
        Func<Task> executar = () => service.ObterAbertaAsync(42);

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();
        _repository.Verify(r => r.ObterAbertaAsync(42), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-3509")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComFalhaNaPersistencia_DevePropagarFalhaSemInventarResultados()
    {
        // Arrange
        var erro = new InvalidOperationException("Falha simulada na persistência.");

        _repository.Setup(r => r.ConsultarAbertasAsync(1, 30)).ThrowsAsync(erro);

        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act
        Func<Task> executar = () => service.ConsultarAbertasAsync();

        // Assert
        var excecao = await executar.Should().ThrowAsync<InvalidOperationException>();

        excecao.Which.Should().BeSameAs(erro);
        _repository.Verify(r => r.ConsultarAbertasAsync(1, 30), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 30)]
    [InlineData(2, 30)]
    [InlineData(1, 99)]
    [InlineData(1, 100)]
    [Trait("TestCase", "TC-UT-LIC-9501")]
    [Trait("Issue", "I095")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasGestorAsync_ComGestorEPaginacaoValida_DeveDevolverPaginaCompleta(
        int numeroPagina, int tamanhoPagina)
    {
        // Arrange
        var esperado = new Pagina<LicitacaoDTO>([CriarResultadoGestor()], numeroPagina, tamanhoPagina, 1);
        var autorizacao = new Mock<IAutorizacao>();
        autorizacao.Setup(a => a.ExigirGestaoLicitacoes()).Returns(7);
        _repository.Setup(r => r.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina)).ReturnsAsync(esperado);
        var service = new LicitacaoService(_repository.Object, autorizacao.Object);

        // Act
        var resultado = await service.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina);

        // Assert
        resultado.Should().BeEquivalentTo(esperado);
        autorizacao.Verify(a => a.ExigirGestaoLicitacoes(), Times.Once);
        _repository.Verify(r => r.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina), Times.Once);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(-1, 30)]
    [InlineData(int.MinValue, 30)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 101)]
    [InlineData(1, int.MaxValue)]
    [Trait("TestCase", "TC-UT-LIC-9502")]
    [Trait("Issue", "I095")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasGestorAsync_ComPaginacaoForaDosLimites_DeveRecusarSemConsultarRepository(
        int numeroPagina, int tamanhoPagina)
    {
        // Arrange
        var service = new LicitacaoService(_repository.Object, new Mock<IAutorizacao>().Object);

        // Act
        Func<Task> executar = () => service.ConsultarAbertasGestorAsync(numeroPagina, tamanhoPagina);

        // Assert
        await executar.Should().ThrowAsync<PedidoInvalidoException>();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-LIC-9503")]
    [Trait("Issue", "I095")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasGestorAsync_SemPerfilDeGestorNaWeb_DeveRecusarSemConsultarRepository()
    {
        // Arrange
        var autorizacao = new Mock<IAutorizacao>();
        autorizacao.Setup(a => a.ExigirGestaoLicitacoes())
            .Throws(new AcessoNegadoException("A gestão de licitações exige GestorStock na Web."));
        var service = new LicitacaoService(_repository.Object, autorizacao.Object);

        // Act
        Func<Task> executar = () => service.ConsultarAbertasGestorAsync();

        // Assert
        await executar.Should().ThrowAsync<AcessoNegadoException>();
        _repository.VerifyNoOtherCalls();
    }

    private static LicitacaoDTO CriarResultadoGestor() => new(
        42, 5, "Arroz", UnidadeMedida.Quilograma, 12.5m, 7,
        new DateTimeOffset(2089, 12, 1, 12, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2090, 1, 2, 12, 0, 0, TimeSpan.Zero), EstadoLicitacao.Aberto);

    private static LicitacaoPublica CriarResultado() => new(
        42, 5, "Arroz", UnidadeMedida.Quilograma, 12.5m,
        new DateTimeOffset(2090, 1, 2, 12, 0, 0, TimeSpan.Zero), EstadoLicitacao.Aberto);
}