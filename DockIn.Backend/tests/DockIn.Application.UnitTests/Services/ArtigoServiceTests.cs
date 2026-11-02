using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;
using Xunit;

namespace DockIn.Application.UnitTests.Services;

public class ArtigoServiceTests
{
    private readonly Mock<IArtigoRepository> _repository;
    private readonly ArtigoService _service;

    public ArtigoServiceTests()
    {
        _repository = new Mock<IArtigoRepository>();
        _service = new ArtigoService(_repository.Object);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CriarAsync_DadosValidos_CriaArtigo(bool requerValidade)
    {
        // Arrange
        var dto = CriarDto() with { RequerValidade = requerValidade };

        // Act
        var resultado = await _service.CriarAsync(dto);

        // Assert
        Assert.Equal("Parafuso", resultado.Nome);
        Assert.True(resultado.Ativo);
        Assert.Equal(requerValidade, resultado.RequerValidade);

        _repository.Verify(
            r => r.AdicionarAsync(It.Is<Artigo>(a => a.RequerValidade == requerValidade)),
            Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AtualizarAsync_PropagaRequerValidade(bool requerValidade)
    {
        var artigo = CriarEntidade();
        artigo.AlterarExigenciaValidade(!requerValidade);
        _repository.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(artigo);
        var dto = new AtualizarArtigoDto("Parafuso", null, "Unidade", requerValidade, "10");

        var resultado = await _service.AtualizarAsync(1, dto);

        Assert.Equal(requerValidade, resultado.RequerValidade);
        _repository.Verify(r => r.AtualizarAsync(
            It.Is<Artigo>(a => a.RequerValidade == requerValidade)), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("TestCase", "TC-UT-ART-101")]
    [Trait("Area", "ART")]
    public async Task AtualizarAsync_AlterarExigenciaValidadeComLotes_LancaConflito(bool requerValidade)
    {
        // Arrange
        var artigo = CriarEntidade();
        artigo.AlterarExigenciaValidade(!requerValidade);
        _repository.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(artigo);
        _repository.Setup(r => r.TemLotesAsync(1)).ReturnsAsync(true);
        var dto = new AtualizarArtigoDto("Parafuso", null, "Unidade", requerValidade, "10");

        // Act
        var excecao = await Assert.ThrowsAsync<ErroArtigoException>(() => _service.AtualizarAsync(1, dto));

        // Assert
        Assert.Equal("VALIDADE_EM_USO", excecao.Codigo);
        Assert.Equal(!requerValidade, artigo.RequerValidade);
        _repository.Verify(r => r.AtualizarAsync(It.IsAny<Artigo>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC-UT-ART-102")]
    [Trait("Area", "ART")]
    public async Task AtualizarAsync_ManterExigenciaValidadeComLotes_Atualiza()
    {
        // Arrange
        var artigo = CriarEntidade();
        _repository.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(artigo);
        _repository.Setup(r => r.TemLotesAsync(1)).ReturnsAsync(true);
        var dto = new AtualizarArtigoDto("Outro nome", null, "Unidade", artigo.RequerValidade, "10");

        // Act
        var resultado = await _service.AtualizarAsync(1, dto);

        // Assert
        Assert.Equal("Outro nome", resultado.Nome);
        _repository.Verify(r => r.AtualizarAsync(artigo), Times.Once);
    }

    [Fact]
    public async Task ObterPorIdAsync_ArtigoExistente_DevolveArtigo()
    {
        // Arrange
        var artigo = CriarEntidade();

        _repository
            .Setup(r => r.ObterPorIdAsync(1))
            .ReturnsAsync(artigo);

        // Act
        var resultado = await _service.ObterPorIdAsync(1);

        // Assert
        Assert.Equal("Parafuso", resultado.Nome);
        Assert.Equal("Unidade", resultado.Unidade);
    }

    [Fact]
    public async Task CT_ART_11_ArtigoInexistente_LancaExcecao()
    {
        // Arrange
        _repository
            .Setup(r => r.ObterPorIdAsync(999))
            .ReturnsAsync((Artigo?)null);

        // Act
        var excecao = await Assert.ThrowsAsync<ErroArtigoException>(
            () => _service.ObterPorIdAsync(999));

        // Assert
        Assert.Equal("ARTIGO_NAO_ENCONTRADO", excecao.Codigo);
    }

    [Fact]
    public async Task CT_ART_06_AlterarUnidadeComReferencias_LancaConflito()
    {
        // Arrange
        var artigo = CriarEntidade();

        _repository
            .Setup(r => r.ObterPorIdAsync(1))
            .ReturnsAsync(artigo);

        _repository
            .Setup(r => r.TemReferenciasAsync(1))
            .ReturnsAsync(true);

        var dto = new AtualizarArtigoDto(
            "Parafuso",
            null,
            "Quilograma",
            false,
            "10");

        // Act
        var excecao = await Assert.ThrowsAsync<ErroArtigoException>(
            () => _service.AtualizarAsync(1, dto));

        // Assert
        Assert.Equal("UNIDADE_EM_USO", excecao.Codigo);
        Assert.Equal(UnidadeMedida.Unidade, artigo.Unidade);

        _repository.Verify(
            r => r.AtualizarAsync(It.IsAny<Artigo>()),
            Times.Never);
    }

    [Fact]
    public async Task CT_ART_07_DesativarArtigo_AlteraEstado()
    {
        // Arrange
        var artigo = CriarEntidade();

        _repository
            .Setup(r => r.ObterPorIdAsync(1))
            .ReturnsAsync(artigo);

        var dto = new AlterarEstadoArtigoDto(false);

        // Act
        var resultado = await _service.AlterarEstadoAsync(1, dto);

        // Assert
        Assert.False(resultado.Ativo);
        Assert.False(artigo.Ativo);

        _repository.Verify(
            r => r.AtualizarAsync(It.IsAny<Artigo>()),
            Times.Once);
    }

    [Fact]
    public async Task CT_ART_07_ReativarArtigo_AlteraEstado()
    {
        // Arrange
        var artigo = CriarEntidade();
        artigo.Desativar();

        _repository
            .Setup(r => r.ObterPorIdAsync(1))
            .ReturnsAsync(artigo);

        var dto = new AlterarEstadoArtigoDto(true);

        // Act
        var resultado = await _service.AlterarEstadoAsync(1, dto);

        // Assert
        Assert.True(resultado.Ativo);
        Assert.True(artigo.Ativo);
    }

    [Fact]
    public async Task CT_ART_12_ListarUnidades_DevolvePrecisaoCorreta()
    {
        // Arrange
        _repository
            .Setup(r => r.ListarUnidadesAsync())
            .ReturnsAsync(new[]
            {
                UnidadeMedida.Unidade,
                UnidadeMedida.Caixa,
                UnidadeMedida.Quilograma,
                UnidadeMedida.Litro
            }.AsEnumerable());

        // Act
        var resultado = await _service.ListarUnidadesAsync();

        // Assert
        Assert.Equal(4, resultado.Itens.Count());

        Assert.Contains(resultado.Itens,
            u => u.Codigo == "Unidade" && u.CasasDecimais == 0);

        Assert.Contains(resultado.Itens,
            u => u.Codigo == "Caixa" && u.CasasDecimais == 0);

        Assert.Contains(resultado.Itens,
            u => u.Codigo == "Quilograma" && u.CasasDecimais == 3);

        Assert.Contains(resultado.Itens,
            u => u.Codigo == "Litro" && u.CasasDecimais == 3);
    }

    private static CriarArtigoDto CriarDto()
    {
        return new CriarArtigoDto(
            "Parafuso",
            "Parafuso metálico",
            "Unidade",
            false,
            "10");
    }

    private static Artigo CriarEntidade()
    {
        return Artigo.Criar(
            "Parafuso",
            null,
            UnidadeMedida.Unidade,
            false,
            10m);
    }
}
