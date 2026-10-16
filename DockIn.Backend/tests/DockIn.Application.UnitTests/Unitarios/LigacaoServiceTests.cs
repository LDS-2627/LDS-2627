using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;
namespace Application.Tests;

public class LigacaoServiceTests
{
    private readonly Mock<ILigacaoRepository> ligacoes = new(MockBehavior.Strict);
    private readonly Mock<ILocalizacaoRepository> locais = new(MockBehavior.Strict);
    private readonly Mock<IArmazemRepository> armazens = new(MockBehavior.Strict);
    private readonly Armazem armazem = new(1, "Porto");
    private readonly Localizacao a = new(10, 1, "A", "Zona", true);
    private readonly Localizacao b = new(20, 1, "B", "Zona", true);
    private readonly Localizacao c = new(30, 1, "C", "Zona", true);
    private LigacaoService Service => new(ligacoes.Object, locais.Object, armazens.Object);

    public LigacaoServiceTests()
    {
        armazens.Setup(r => r.ObterArmazemPorId(1)).ReturnsAsync(armazem);
        locais.Setup(r => r.ObterLocalizacao(1, 10)).ReturnsAsync(a);
        locais.Setup(r => r.ObterLocalizacao(1, 20)).ReturnsAsync(b);
        locais.Setup(r => r.ObterLocalizacao(1, 30)).ReturnsAsync(c);
    }
    [Fact]
    public async Task LigacaoInversaDuplicadaRecusada()
    {
        ligacoes.Setup(r => r.ObterLigacao(10, 20)).ReturnsAsync(new LigacaoLocalizacao(a, b));
        await Assert.ThrowsAsync<LigacaoDuplicadaException>(() => Service.CriarAsync(new(1, 20, 10)));
        ligacoes.Verify(r => r.CriarLigacao(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }
    [Fact]
    public async Task ArmazensDiferentesNaoCriamLigacao()
    {
        // Um extremo de outro armazém não é encontrado na consulta limitada ao armazém 1.
        locais.Setup(r => r.ObterLocalizacao(1, 20)).ReturnsAsync((Localizacao?)null);
        await Assert.ThrowsAsync<LocalizacaoNaoEncontradaException>(() => Service.CriarAsync(new(1, 10, 20)));
        ligacoes.Verify(r => r.CriarLigacao(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }
    [Fact]
    public async Task PropriaLocalizacaoRecusada()
    {
        await Assert.ThrowsAsync<LigacaoInvalidaException>(() => Service.CriarAsync(new(1, 10, 10)));
        ligacoes.Verify(r => r.CriarLigacao(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }
    [Fact]
    public async Task AdjacenciaDiretaPreservaEstadoERemocaoPreservaLocais()
    {
        var ab = new LigacaoLocalizacao(a, b); var bc = new LigacaoLocalizacao(b, c); b.Desativar();
        ligacoes.Setup(r => r.ObterLigacoes(1)).ReturnsAsync(new[] { ab, bc });
        ligacoes.Setup(r => r.ObterLigacao(10, 20)).ReturnsAsync(ab);
        ligacoes.Setup(r => r.RemoverLigacao(ab)).Returns(Task.CompletedTask);
        var vizinho = Assert.Single(await Service.ObterAdjacentesAsync(1, 10));
        Assert.Equal(20L, vizinho.LocalizacaoId); Assert.False(vizinho.Ativo);
        await Service.RemoverAsync(1, 20, 10);
        ligacoes.Verify(r => r.RemoverLigacao(ab), Times.Once);
        Assert.Equal("A", a.Codigo); Assert.Equal("B", b.Codigo); Assert.Equal("C", c.Codigo);
    }
    [Fact]
    public async Task ArmazemInativoNaoPermiteLigacao()
    {
        armazem.Inativar();
        await Assert.ThrowsAsync<DomainException>(() => Service.CriarAsync(new(1, 10, 20)));
        ligacoes.Verify(r => r.CriarLigacao(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }
    [Fact]
    public async Task LigacaoValidaPersisteParCanonico()
    {
        ligacoes.Setup(r => r.ObterLigacao(10, 20)).ReturnsAsync((LigacaoLocalizacao?)null);
        ligacoes.Setup(r => r.CriarLigacao(It.IsAny<LigacaoLocalizacao>())).Returns(Task.CompletedTask);
        var resposta = await Service.CriarAsync(new(1, 20, 10));
        Assert.Equal(10L, resposta.LocalizacaoAId); Assert.Equal(20L, resposta.LocalizacaoBId);
        ligacoes.Verify(r => r.CriarLigacao(It.Is<LigacaoLocalizacao>(l =>
            l.ArmazemId == 1 && l.LocalizacaoAId == 10 && l.LocalizacaoBId == 20)), Times.Once);
    }
}
