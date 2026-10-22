using DockIn.Application.Abstractions;
using DockIn.Application.Exceptions;
using DockIn.Application.Service;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;

namespace Application.Tests;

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

    [Fact]
    public async Task CriarNormalizaDadosEPersiste()
    {
        var resultado = await Service.CriarAsync(new(1, " a ", " Rack "));

        Assert.Equal("a", resultado.Codigo);
        Assert.Equal("Rack", resultado.Tipo);
        Assert.True(resultado.Ativo);
        locais.Verify(r => r.AdicionarAsync(It.Is<Localizacao>(l => l.ArmazemId == 1 && l.Codigo == "a")), Times.Once);
    }

    [Fact]
    public async Task CodigoDuplicadoNaoCriaRegisto()
    {
        locais.Setup(r => r.CodigoExisteAsync(1, "A", null)).ReturnsAsync(true);

        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(() => Service.CriarAsync(new(1, " A ", "Rack")));
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task ArmazemInexistenteRecusado()
    {
        armazens.Setup(r => r.ObterPorIdAsync(99)).ReturnsAsync((Armazem?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => Service.CriarAsync(new(99, "A", "Rack")));
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task ArmazemInativoNaoPermiteCriarAlterarNemMudarEstado()
    {
        var local = Localizacao.Criar(1, "A", "Zona").ComId(10);
        locais.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(local);
        armazem.Inativar();

        await Assert.ThrowsAsync<RecursoInativoException>(() => Service.CriarAsync(new(1, "B", "Rack")));
        await Assert.ThrowsAsync<RecursoInativoException>(() => Service.AlterarAsync(10, new("B", "Piso")));
        await Assert.ThrowsAsync<RecursoInativoException>(() => Service.AlterarEstadoAsync(10, false));
        Assert.Equal("A", local.Codigo);
        Assert.True(local.Ativo);
        locais.Verify(r => r.AdicionarAsync(It.IsAny<Localizacao>()), Times.Never);
        locais.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task AlterarDadosEEstado()
    {
        var local = Localizacao.Criar(1, "A", "Rack").ComId(10);
        locais.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(local);

        await Service.AlterarAsync(10, new("B", "Piso"));
        var resultado = await Service.AlterarEstadoAsync(10, false);

        Assert.Equal("B", resultado.Codigo);
        Assert.Equal("Piso", resultado.Tipo);
        Assert.False(resultado.Ativo);
        locais.Verify(r => r.CodigoExisteAsync(1, "B", 10), Times.Once);
        locais.Verify(r => r.AtualizarAsync(local), Times.Exactly(2));
    }

    [Fact]
    public async Task EdicaoDuplicadaNaoPersiste()
    {
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(Localizacao.Criar(1, "B", "Piso").ComId(20));
        locais.Setup(r => r.CodigoExisteAsync(1, "A", 20)).ReturnsAsync(true);

        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(() => Service.AlterarAsync(20, new("A", "Zona")));
        locais.Verify(r => r.AtualizarAsync(It.IsAny<Localizacao>()), Times.Never);
    }

    [Fact]
    public async Task LocalizacaoInexistenteRecusada()
    {
        locais.Setup(r => r.ObterPorIdAsync(99)).ReturnsAsync((Localizacao?)null);

        await Assert.ThrowsAsync<LocalizacaoNaoEncontradaException>(() => Service.ObterPorIdAsync(99));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task PaginacaoInvalidaRecusada(int pagina, int tamanho)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.ListarAsync(pagina, tamanho, null, null));
        locais.Verify(r => r.ListarAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<long?>(), It.IsAny<bool?>()), Times.Never);
    }
}
