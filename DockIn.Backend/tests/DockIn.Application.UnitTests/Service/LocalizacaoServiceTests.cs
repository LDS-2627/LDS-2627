using DockIn.Application.DTOs.Localizacao;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

public class LocalizacaoServiceTests
{
    private readonly Mock<ILocalizacaoRepository> locais = new(MockBehavior.Strict);
    private readonly Mock<IArmazemRepository> armazens = new(MockBehavior.Strict);
    private readonly Armazem armazem = Armazem.Criar("Porto", null);
    private LocalizacaoService Service => new(locais.Object, armazens.Object);

    public LocalizacaoServiceTests()
    {
        armazens.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(armazem);
        locais.Setup(r => r.CodigoExisteAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long?>())).ReturnsAsync(false);
        locais.Setup(r => r.AdicionarAsync(It.IsAny<Localizacao>())).Returns(Task.CompletedTask);
        locais.Setup(r => r.AtualizarAsync(It.IsAny<Localizacao>())).Returns(Task.CompletedTask);
    }

    [Trait("TestCase", "TC-UT-LOC-46022")]
    [Fact]
    public async Task CriarAsync_ComDadosValidos_NormalizaEPersiste()
    {
        var resultado = await Service.CriarAsync(new(1, " a ", " Rack "));

        resultado.Codigo.Should().Be("a");
        resultado.Tipo.Should().Be("Rack");
        resultado.Ativo.Should().BeTrue();
        locais.Verify(r => r.AdicionarAsync(It.Is<Localizacao>(l => l.ArmazemId == 1 && l.Codigo == "a")), Times.Once);
    }

    [Trait("TestCase", "TC-UT-LOC-46021")]
    [Fact]
    public async Task CriarAsync_ComCodigoDuplicado_NaoCriaRegisto()
    {
        locais.Setup(r => r.CodigoExisteAsync(1, "A", null)).ReturnsAsync(true);

        (await FluentActions.Awaiting(() => Service.CriarAsync(new(1, " A ", "Rack"))).Should().ThrowExactlyAsync<ConflitoException>()).Which.Codigo.Should().Be("REFERENCIA_DUPLICADA");
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46020")]
    [Fact]
    public async Task CriarAsync_ComArmazemInexistente_Recusa()
    {
        armazens.Setup(r => r.ObterPorIdAsync(99)).ReturnsAsync((Armazem?)null);

        await FluentActions.Awaiting(() => Service.CriarAsync(new(99, "A", "Rack"))).Should().ThrowExactlyAsync<NotFoundException>();
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46019")]
    [Fact]
    public async Task CriarAsync_ComArmazemInativo_RecusaCriacaoAlteracaoEEstado()
    {
        var local = Localizacao.Criar(1, "A", "Zona").ComId(10);
        locais.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(local);
        armazem.Inativar();

        await FluentActions.Awaiting(() => Service.CriarAsync(new(1, "B", "Rack"))).Should().ThrowExactlyAsync<RecursoInativoException>();
        await FluentActions.Awaiting(() => Service.AlterarAsync(10, new("B", "Piso"))).Should().ThrowExactlyAsync<RecursoInativoException>();
        await FluentActions.Awaiting(() => Service.AlterarEstadoAsync(10, false)).Should().ThrowExactlyAsync<RecursoInativoException>();
        local.Codigo.Should().Be("A");
        local.Ativo.Should().BeTrue();
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
        locais.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46018")]
    [Fact]
    public async Task AlterarAsync_ComDadosEEstadoValidos_AtualizaEPersiste()
    {
        var local = Localizacao.Criar(1, "A", "Rack").ComId(10);
        locais.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(local);

        await Service.AlterarAsync(10, new("B", "Piso"));
        var resultado = await Service.AlterarEstadoAsync(10, false);

        resultado.Codigo.Should().Be("B");
        resultado.Tipo.Should().Be("Piso");
        resultado.Ativo.Should().BeFalse();
        locais.Verify(r => r.CodigoExisteAsync(1, "B", 10), Times.Once);
        locais.Verify(r => r.AtualizarAsync(local), Times.Exactly(2));
    }

    [Trait("TestCase", "TC-UT-LOC-46017")]
    [Fact]
    public async Task AlterarAsync_ComCodigoDuplicado_NaoPersiste()
    {
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(Localizacao.Criar(1, "B", "Piso").ComId(20));
        locais.Setup(r => r.CodigoExisteAsync(1, "A", 20)).ReturnsAsync(true);

        (await FluentActions.Awaiting(() => Service.AlterarAsync(20, new("A", "Zona"))).Should().ThrowExactlyAsync<ConflitoException>()).Which.Codigo.Should().Be("REFERENCIA_DUPLICADA");
        locais.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46016")]
    [Fact]
    public async Task ObterPorIdAsync_ComLocalizacaoInexistente_Recusa()
    {
        locais.Setup(r => r.ObterPorIdAsync(99)).ReturnsAsync((Localizacao?)null);

        await FluentActions.Awaiting(() => Service.ObterPorIdAsync(99)).Should().ThrowExactlyAsync<LocalizacaoNaoEncontradaException>();
    }

    [Trait("TestCase", "TC-UT-LOC-46015")]
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task ListarAsync_ComPaginacaoInvalida_Recusa(int pagina, int tamanho)
    {
        await FluentActions.Awaiting(() => Service.ListarAsync(new FiltroLocalizacoesDTO(pagina, tamanho))).Should().ThrowExactlyAsync<ArgumentException>();
        locais.Verify(r => r.ListarAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("TestCase", "TC-UT-STK-9501"), Trait("Issue", "I095"), Trait("Area", "STK")]
    public async Task ListarPorArmazemAsync_ComArmazemExistente_FiltraPeloArmazemDaRota(bool? ativa)
    {
        // Arrange
        var local = Localizacao.Criar(1, "A", "Zona").ComId(10);
        locais.Setup(r => r.ListarAsync(1, 30, 1, ativa)).ReturnsAsync(([local], 1L));

        // Act
        var (itens, total) = await Service.ListarPorArmazemAsync(1, 1, 30, ativa);

        // Assert
        total.Should().Be(1);
        itens.Should().ContainSingle().Which.Should().BeEquivalentTo(new LocalizacaoDTO(10, 1, "A", "Zona", true));
        locais.Verify(r => r.ListarAsync(1, 30, 1, ativa), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-9502"), Trait("Issue", "I095"), Trait("Area", "STK")]
    public async Task ListarPorArmazemAsync_ComArmazemInativo_ContinuaConsultavel()
    {
        // Arrange
        armazem.Inativar();
        locais.Setup(r => r.ListarAsync(1, 30, 1, null)).ReturnsAsync(([], 0L));

        // Act
        var (itens, total) = await Service.ListarPorArmazemAsync(1, 1, 30, null);

        // Assert
        total.Should().Be(0);
        itens.Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-UT-STK-9503"), Trait("Issue", "I095"), Trait("Area", "STK")]
    public async Task ListarPorArmazemAsync_ComArmazemInexistente_RecusaSemListar()
    {
        // Arrange
        armazens.Setup(r => r.ObterPorIdAsync(99)).ReturnsAsync((Armazem?)null);

        // Act
        Func<Task> act = () => Service.ListarPorArmazemAsync(99, 1, 30, null);

        // Assert
        await act.Should().ThrowExactlyAsync<NotFoundException>();
        locais.Verify(r => r.ListarAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [Trait("TestCase", "TC-UT-STK-9504"), Trait("Issue", "I095"), Trait("Area", "STK")]
    public async Task ListarPorArmazemAsync_ComPaginacaoInvalida_RecusaSemConsultarRepositorios(int pagina, int tamanho)
    {
        // Arrange
        var service = Service;

        // Act
        Func<Task> act = () => service.ListarPorArmazemAsync(1, pagina, tamanho, null);

        // Assert
        await act.Should().ThrowExactlyAsync<ArgumentException>();
        armazens.Verify(r => r.ObterPorIdAsync(It.IsAny<long>()), Times.Never);
        locais.Verify(r => r.ListarAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<bool?>()), Times.Never);
    }

    [Theory]
    [InlineData("", "Rack")]
    [InlineData("A", "")]
    [Trait("TestCase", "TC-UT-STK-9803"), Trait("Area", "STK")]
    public async Task CriarAsync_ComDadosInvalidos_TraduzErroDeDominioSemPersistir(string codigo, string tipo)
    {
        // Arrange
        var service = Service;

        // Act
        Func<Task> act = () => service.CriarAsync(new(1, codigo, tipo));

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Theory]
    [InlineData("", "Rack")]
    [InlineData("A", "")]
    [Trait("TestCase", "TC-UT-STK-9804"), Trait("Area", "STK")]
    public async Task AlterarAsync_ComDadosInvalidos_TraduzErroDeDominioSemPersistir(string codigo, string tipo)
    {
        // Arrange
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(Localizacao.Criar(1, "B", "Piso").ComId(20));

        // Act
        Func<Task> act = () => Service.AlterarAsync(20, new(codigo, tipo));

        // Assert
        await act.Should().ThrowAsync<PedidoInvalidoException>();
        locais.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }
}
