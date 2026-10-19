using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;
namespace Application.Tests;

public class LocalizacaoServiceTests
{
    private readonly Mock<ILocalizacaoRepository> locais = new(MockBehavior.Strict);
    private readonly Mock<IArmazemRepository> armazens = new(MockBehavior.Strict);
    private readonly Armazem armazem = new(1, "Porto");
    private LocalizacaoService Service => new(locais.Object, armazens.Object);

    public LocalizacaoServiceTests()
    {
        armazens.Setup(r => r.ObterArmazemPorId(1)).ReturnsAsync(armazem);
        locais.Setup(r => r.CodigoExiste(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<long>())).ReturnsAsync(false);
        locais.Setup(r => r.CriarLocalizacao(It.IsAny<Localizacao>()))
            .Returns((Localizacao l) => Task.FromResult(new Localizacao(10, l.ArmazemId, l.Codigo, l.Tipo, l.Ativo)));
        locais.Setup(r => r.GuardarAlteracoes()).Returns(Task.CompletedTask);
    }
    [Fact]
    public async Task CriarEConsultar()
    {
        var resultado = await Service.CriarAsync(new(1, " a ", "Rack"));
        locais.Setup(r => r.ObterLocalizacao(1, 10)).ReturnsAsync(new Localizacao(10, 1, "a", "Rack", true));
        var obtido = await Service.ObterAsync(1, resultado.LocalizacaoId);
        Assert.Equal("a", obtido.Codigo); Assert.Equal("Rack", obtido.Tipo); Assert.True(obtido.Ativo);
        locais.Verify(r => r.CriarLocalizacao(It.Is<Localizacao>(l => l.Codigo == "a" && l.Tipo == "Rack")), Times.Once);
    }
    [Fact]
    public async Task CodigoDuplicadoNaoCriaRegisto()
    {
        locais.Setup(r => r.CodigoExiste(1, "A", 0)).ReturnsAsync(true);
        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(() => Service.CriarAsync(new(1, " A ", "Rack")));
        locais.Verify(r => r.CriarLocalizacao(It.IsAny<Localizacao>()), Times.Never);
    }
    [Fact]
    public async Task MesmoCodigoNoutroArmazemPermitido()
    {
        armazens.Setup(r => r.ObterArmazemPorId(2)).ReturnsAsync(new Armazem(2, "Lisboa"));
        await Service.CriarAsync(new(1, "A", "Rack"));
        await Service.CriarAsync(new(2, "A", "Rack"));
        locais.Verify(r => r.CodigoExiste(1, "A", 0), Times.Once);
        locais.Verify(r => r.CodigoExiste(2, "A", 0), Times.Once);
        locais.Verify(r => r.CriarLocalizacao(It.IsAny<Localizacao>()), Times.Exactly(2));
    }
    [Fact]
    public async Task ArmazemInexistenteRecusado()
    {
        armazens.Setup(r => r.ObterArmazemPorId(99)).ReturnsAsync((Armazem?)null);
        await Assert.ThrowsAsync<NotFoundException>(() => Service.CriarAsync(new(99, "A", "Rack")));
        locais.Verify(r => r.CriarLocalizacao(It.IsAny<Localizacao>()), Times.Never);
    }
    [Fact]
    public async Task ArmazemInativoRecusado()
    {
        armazem.Inativar();
        await Assert.ThrowsAsync<DomainException>(() => Service.CriarAsync(new(1, "A", "Rack")));
        locais.Verify(r => r.CriarLocalizacao(It.IsAny<Localizacao>()), Times.Never);
    }
    [Fact]
    public async Task AlterarDadosEEstado()
    {
        var local = new Localizacao(10, 1, "A", "Rack", true);
        locais.Setup(r => r.ObterLocalizacao(1, 10)).ReturnsAsync(local);
        await Service.AlterarAsync(1, 10, new("B", "Piso"));
        var resultado = await Service.AlterarEstadoAsync(1, 10, false);
        Assert.Equal("B", resultado.Codigo); Assert.Equal("Piso", resultado.Tipo); Assert.False(resultado.Ativo);
        Assert.True((await Service.AlterarEstadoAsync(1, 10, true)).Ativo);
        locais.Verify(r => r.GuardarAlteracoes(), Times.Exactly(3));
    }
    [Fact]
    public async Task EdicaoDuplicadaNaoAlteraDados()
    {
        var local = new Localizacao(20, 1, "B", "Piso", true);
        locais.Setup(r => r.ObterLocalizacao(1, 20)).ReturnsAsync(local);
        locais.Setup(r => r.CodigoExiste(1, "A", 20)).ReturnsAsync(true);
        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(() => Service.AlterarAsync(1, 20, new("A", "Zona")));
        Assert.Equal("B", local.Codigo); Assert.Equal("Piso", local.Tipo);
        locais.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task PaginacaoInvalidaRecusada(int pagina, int tamanho)
    {
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(() => Service.ListarAsync(pagina, tamanho));
        locais.Verify(r => r.ObterLocalizacaoPaginada(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }
    [Fact]
    public async Task CodigosDistintosPorMaiusculasPermitidos()
    {
        await Service.CriarAsync(new(1, "A", "Rack"));
        await Service.CriarAsync(new(1, "a", "Rack"));
        locais.Verify(r => r.CodigoExiste(1, "A", 0), Times.Once);
        locais.Verify(r => r.CodigoExiste(1, "a", 0), Times.Once);
        locais.Verify(r => r.CriarLocalizacao(It.Is<Localizacao>(l => l.Codigo == "A")), Times.Once);
        locais.Verify(r => r.CriarLocalizacao(It.Is<Localizacao>(l => l.Codigo == "a")), Times.Once);
    }
    [Fact]
    public async Task ArmazemInativoNaoPermiteEdicaoOuEstado()
    {
        var local = new Localizacao(10, 1, "A", "Zona", true);
        locais.Setup(r => r.ObterLocalizacao(1, 10)).ReturnsAsync(local); armazem.Inativar();
        await Assert.ThrowsAsync<DomainException>(() => Service.AlterarAsync(1, 10, new("B", "Piso")));
        await Assert.ThrowsAsync<DomainException>(() => Service.AlterarEstadoAsync(1, 10, false));
        Assert.Equal("A", local.Codigo); Assert.True(local.Ativo);
        locais.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }
    [Fact]
    public async Task TipoVazioNaoCriaNemEditaLocalizacao()
    {
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(() => Service.CriarAsync(new(1, "A", " ")));
        locais.Verify(r => r.CriarLocalizacao(It.IsAny<Localizacao>()), Times.Never);
        var local = new Localizacao(10, 1, "A", "Zona", true);
        locais.Setup(r => r.ObterLocalizacao(1, 10)).ReturnsAsync(local);
        await Assert.ThrowsAsync<LocalizacaoInvalidaException>(() => Service.AlterarAsync(1, 10, new("B", " ")));
        Assert.Equal("A", local.Codigo); Assert.Equal("Zona", local.Tipo);
        locais.Verify(r => r.GuardarAlteracoes(), Times.Never);
    }
}
