using DockIn.Application.Dtos.Artigos;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Service;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using Moq;
using Xunit;
using FluentAssertions;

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

    [Trait("TestCase", "TC-UT-ART-46018")]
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
        resultado.Nome.Should().Be("Parafuso");
        resultado.Ativo.Should().BeTrue();
        resultado.RequerValidade.Should().Be(requerValidade);

        _repository.Verify(
            r => r.AdicionarAsync(It.Is<Artigo>(a => a.RequerValidade == requerValidade)),
            Times.Once);
    }

    [Trait("TestCase", "TC-UT-ART-46017")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AtualizarAsync_SemLotes_PropagaRequerValidade(bool requerValidade)
    {
        var artigo = CriarEntidade();
        artigo.AlterarExigenciaValidade(!requerValidade);
        _repository.Setup(r => r.ObterPorIdAsync(1)).ReturnsAsync(artigo);
        var dto = new AtualizarArtigoDto("Parafuso", null, "Unidade", requerValidade, "10");

        var resultado = await _service.AtualizarAsync(1, dto);

        resultado.RequerValidade.Should().Be(requerValidade);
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
        var excecao = (await FluentActions.Awaiting(() => _service.AtualizarAsync(1, dto)).Should().ThrowExactlyAsync<ErroArtigoException>()).Which;

        // Assert
        excecao.Codigo.Should().Be("VALIDADE_EM_USO");
        artigo.RequerValidade.Should().Be(!requerValidade);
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
        resultado.Nome.Should().Be("Outro nome");
        _repository.Verify(r => r.AtualizarAsync(artigo), Times.Once);
    }

    [Trait("TestCase", "TC-UT-ART-46016")]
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
        resultado.Nome.Should().Be("Parafuso");
        resultado.Unidade.Should().Be("Unidade");
    }

    [Trait("TestCase", "TC-UT-ART-46015")]
    [Fact]
    public async Task ObterPorIdAsync_ComArtigoInexistente_LancaErroArtigoException()
    {
        // Arrange
        _repository
            .Setup(r => r.ObterPorIdAsync(999))
            .ReturnsAsync((Artigo?)null);

        // Act
        var excecao = (await FluentActions.Awaiting(() => _service.ObterPorIdAsync(999)).Should().ThrowExactlyAsync<ErroArtigoException>()).Which;

        // Assert
        excecao.Codigo.Should().Be("ARTIGO_NAO_ENCONTRADO");
    }

    [Trait("TestCase", "TC-UT-ART-46014")]
    [Fact]
    public async Task AtualizarAsync_ComAlteracaoDeUnidadeEReferencias_LancaConflito()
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
        var excecao = (await FluentActions.Awaiting(() => _service.AtualizarAsync(1, dto)).Should().ThrowExactlyAsync<ErroArtigoException>()).Which;

        // Assert
        excecao.Codigo.Should().Be("UNIDADE_EM_USO");
        artigo.Unidade.Should().Be(UnidadeMedida.Unidade);

        _repository.Verify(
            r => r.AtualizarAsync(It.IsAny<Artigo>()),
            Times.Never);
    }

    [Trait("TestCase", "TC-UT-ART-46013")]
    [Fact]
    public async Task AlterarEstadoAsync_ComArtigoAtivo_DesativaArtigo()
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
        resultado.Ativo.Should().BeFalse();
        artigo.Ativo.Should().BeFalse();

        _repository.Verify(
            r => r.AtualizarAsync(It.IsAny<Artigo>()),
            Times.Once);
    }

    [Trait("TestCase", "TC-UT-ART-46012")]
    [Fact]
    public async Task AlterarEstadoAsync_ComArtigoInativo_AtivaArtigo()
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
        resultado.Ativo.Should().BeTrue();
        artigo.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ART-46011")]
    [Fact]
    public async Task ListarUnidadesAsync_ComQuatroUnidades_DevolvePrecisaoCorreta()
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
        resultado.Itens.Count().Should().Be(4);

        resultado.Itens.Should().Contain(u => u.Codigo == "Unidade" && u.CasasDecimais == 0);

        resultado.Itens.Should().Contain(u => u.Codigo == "Caixa" && u.CasasDecimais == 0);

        resultado.Itens.Should().Contain(u => u.Codigo == "Quilograma" && u.CasasDecimais == 3);

        resultado.Itens.Should().Contain(u => u.Codigo == "Litro" && u.CasasDecimais == 3);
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
