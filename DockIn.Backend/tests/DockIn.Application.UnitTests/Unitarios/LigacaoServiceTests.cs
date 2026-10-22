using DockIn.Application.Abstractions;
using DockIn.Application.Exceptions;
using DockIn.Application.Service;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;

namespace Application.Tests;

public class LigacaoServiceTests
{
    private readonly Mock<ILigacaoRepository> ligacoes = new(MockBehavior.Strict);
    private readonly Mock<ILocalizacaoRepository> locais = new(MockBehavior.Strict);
    private readonly Mock<IArmazemRepository> armazens = new(MockBehavior.Strict);
    private readonly Armazem armazem = Armazem.Criar("Porto", null);
    private readonly Localizacao a = Localizacao.Criar(1, "A", "Zona").ComId(10);
    private readonly Localizacao b = Localizacao.Criar(1, "B", "Zona").ComId(20);
    private LigacaoService Service => new(ligacoes.Object, locais.Object, armazens.Object);

    public LigacaoServiceTests()
    {
        armazens.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(armazem);
        locais.Setup(r => r.ObterPorIdAsync(10)).ReturnsAsync(a);
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(b);
        ligacoes.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync((LigacaoLocalizacao?)null);
        ligacoes.Setup(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>())).Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task AssegurarCriaParCanonico()
    {
        var resposta = await Service.AssegurarAsync(10, 20);

        Assert.Equal((1L, 10L, 20L), (resposta.ArmazemId, resposta.LocalizacaoAId, resposta.LocalizacaoBId));
        ligacoes.Verify(r => r.AdicionarAsync(It.Is<LigacaoLocalizacao>(l =>
            l.ArmazemId == 1 && l.LocalizacaoAId == 10 && l.LocalizacaoBId == 20)), Times.Once);
    }

    [Fact]
    public async Task AssegurarLigacaoExistenteEIdempotente()
    {
        ligacoes.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(LigacaoLocalizacao.Criar(a, b));

        await Service.AssegurarAsync(10, 20);

        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Theory]
    [InlineData(20, 10)]
    [InlineData(10, 10)]
    [InlineData(0, 10)]
    public async Task ParNaoCanonicoRecusado(long localizacaoAId, long localizacaoBId)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service.AssegurarAsync(localizacaoAId, localizacaoBId));
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Fact]
    public async Task ArmazensDiferentesRecusados()
    {
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(Localizacao.Criar(2, "B", "Zona").ComId(20));

        await Assert.ThrowsAsync<LigacaoInvalidaException>(() => Service.AssegurarAsync(10, 20));
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Fact]
    public async Task ArmazemInativoNaoPermiteLigacao()
    {
        armazem.Inativar();

        await Assert.ThrowsAsync<RecursoInativoException>(() => Service.AssegurarAsync(10, 20));
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Fact]
    public async Task RemoverLigacaoExistente()
    {
        var ligacao = LigacaoLocalizacao.Criar(a, b);
        ligacoes.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(ligacao);
        ligacoes.Setup(r => r.RemoverAsync(ligacao)).Returns(Task.CompletedTask);

        await Service.RemoverAsync(10, 20);

        ligacoes.Verify(r => r.RemoverAsync(ligacao), Times.Once);
    }

    [Fact]
    public async Task RemoverLigacaoInexistenteRecusado()
    {
        await Assert.ThrowsAsync<LigacaoNaoEncontradaException>(() => Service.RemoverAsync(10, 20));
    }
}
