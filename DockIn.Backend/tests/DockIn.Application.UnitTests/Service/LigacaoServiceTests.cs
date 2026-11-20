using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using FluentAssertions;
using Moq;

namespace DockIn.Application.UnitTests.Service;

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

    [Trait("TestCase", "TC-UT-LOC-46014")]
    [Fact]
    public async Task AssegurarAsync_ComParValido_CriaLigacaoCanonica()
    {
        var resposta = await Service.AssegurarAsync(10, 20);

        (resposta.ArmazemId, resposta.LocalizacaoAId, resposta.LocalizacaoBId).Should().Be((1L, 10L, 20L));
        ligacoes.Verify(r => r.AdicionarAsync(It.Is<LigacaoLocalizacao>(l =>
            l.ArmazemId == 1 && l.LocalizacaoAId == 10 && l.LocalizacaoBId == 20)), Times.Once);
    }

    [Trait("TestCase", "TC-UT-LOC-46013")]
    [Fact]
    public async Task AssegurarAsync_ComLigacaoExistente_NaoCriaDuplicado()
    {
        ligacoes.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(LigacaoLocalizacao.Criar(a, b));

        await Service.AssegurarAsync(10, 20);

        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46012")]
    [Theory]
    [InlineData(20, 10)]
    [InlineData(10, 10)]
    [InlineData(0, 10)]
    public async Task AssegurarAsync_ComParNaoCanonico_Recusa(long localizacaoAId, long localizacaoBId)
    {
        await FluentActions.Awaiting(() => Service.AssegurarAsync(localizacaoAId, localizacaoBId)).Should().ThrowExactlyAsync<ArgumentException>();
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46011")]
    [Fact]
    public async Task AssegurarAsync_ComLocalizacoesDeArmazensDiferentes_Recusa()
    {
        locais.Setup(r => r.ObterPorIdAsync(20)).ReturnsAsync(Localizacao.Criar(2, "B", "Zona").ComId(20));

        await FluentActions.Awaiting(() => Service.AssegurarAsync(10, 20)).Should().ThrowExactlyAsync<PedidoInvalidoException>();
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46010")]
    [Fact]
    public async Task AssegurarAsync_ComArmazemInativo_Recusa()
    {
        armazem.Inativar();

        await FluentActions.Awaiting(() => Service.AssegurarAsync(10, 20)).Should().ThrowExactlyAsync<RecursoInativoException>();
        ligacoes.Verify(r => r.AdicionarAsync(It.IsAny<LigacaoLocalizacao>()), Times.Never);
    }

    [Trait("TestCase", "TC-UT-LOC-46009")]
    [Fact]
    public async Task RemoverAsync_ComLigacaoExistente_RemoveUmaVez()
    {
        var ligacao = LigacaoLocalizacao.Criar(a, b);
        ligacoes.Setup(r => r.ObterAsync(10, 20)).ReturnsAsync(ligacao);
        ligacoes.Setup(r => r.RemoverAsync(ligacao)).Returns(Task.CompletedTask);

        await Service.RemoverAsync(10, 20);

        ligacoes.Verify(r => r.RemoverAsync(ligacao), Times.Once);
    }

    [Trait("TestCase", "TC-UT-LOC-46008")]
    [Fact]
    public async Task RemoverAsync_ComLigacaoInexistente_Recusa()
    {
        await FluentActions.Awaiting(() => Service.RemoverAsync(10, 20)).Should().ThrowExactlyAsync<LigacaoNaoEncontradaException>();
    }
}
