
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Xunit;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public class ArtigoTests
{
    [Trait("TestCase", "TC-UT-ART-46010")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Criar_ComDadosValidos_CriaArtigoAtivo(bool requerValidade)
    {
        var artigo = Artigo.Criar(
            "Parafuso",
            "Parafuso de aço",
            UnidadeMedida.Unidade,
            requerValidade,
            10m);

        artigo.Nome.Should().Be("Parafuso");
        artigo.Descricao.Should().Be("Parafuso de aço");
        artigo.Unidade.Should().Be(UnidadeMedida.Unidade);
        artigo.RequerValidade.Should().Be(requerValidade);
        artigo.NivelMinimoStock.Should().Be(10m);
        artigo.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ART-46009")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ComNomeInvalido_LancaExcecao(string? nome)
    {
        FluentActions.Invoking(() =>
            Artigo.Criar(
                nome!,
                null,
                UnidadeMedida.Unidade,
                false,
                10m)).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-ART-46008")]
    [Fact]
    public void Criar_ComMinimoNegativo_LancaExcecao()
    {
        FluentActions.Invoking(() =>
            Artigo.Criar(
                "Parafuso",
                null,
                UnidadeMedida.Unidade,
                false,
                -1m)).Should().Throw<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-ART-46007")]
    [Fact]
    public void AlterarDados_ComNomeValido_AtualizaDados()
    {
        var artigo = CriarArtigo();

        artigo.AlterarDados(
            "Porca",
            "Porca metálica");

        artigo.Nome.Should().Be("Porca");
        artigo.Descricao.Should().Be("Porca metálica");
    }

    [Trait("TestCase", "TC-UT-ART-46006")]
    [Fact]
    public void DefinirMinimo_ComQuantidadeValida_AtualizaMinimo()
    {
        var artigo = CriarArtigo();

        artigo.DefinirMinimo(25m);

        artigo.NivelMinimoStock.Should().Be(25m);
    }

    [Trait("TestCase", "TC-UT-ART-46005")]
    [Fact]
    public void DefinirMinimo_ComQuantidadeInvalida_NaoAlteraMinimo()
    {
        var artigo = CriarArtigo();

        FluentActions.Invoking(() =>
            artigo.DefinirMinimo(-1m)).Should().Throw<ArgumentException>();

        artigo.NivelMinimoStock.Should().Be(10m);
    }

    [Trait("TestCase", "TC-UT-ART-46004")]
    [Fact]
    public void AlterarUnidade_ComMinimoCompativel_AlteraUnidade()
    {
        var artigo = CriarArtigo();

        artigo.AlterarUnidade(UnidadeMedida.Caixa);

        artigo.Unidade.Should().Be(UnidadeMedida.Caixa);
    }

    [Trait("TestCase", "TC-UT-ART-46003")]
    [Fact]
    public void AlterarExigenciaValidade_ComValoresOpostos_AtualizaIndicador()
    {
        var artigo = CriarArtigo();

        artigo.AlterarExigenciaValidade(true);
        artigo.RequerValidade.Should().BeTrue();

        artigo.AlterarExigenciaValidade(false);
        artigo.RequerValidade.Should().BeFalse();
    }

    [Trait("TestCase", "TC-UT-ART-46002")]
    [Fact]
    public void Desativar_ArtigoAtivo_FicaInativo()
    {
        var artigo = CriarArtigo();

        artigo.Desativar();

        artigo.Ativo.Should().BeFalse();
    }

    [Trait("TestCase", "TC-UT-ART-46001")]
    [Fact]
    public void Ativar_ArtigoInativo_FicaAtivo()
    {
        var artigo = CriarArtigo();

        artigo.Desativar();
        artigo.Ativar();

        artigo.Ativo.Should().BeTrue();
    }

    private static Artigo CriarArtigo()
    {
        return Artigo.Criar(
            "Parafuso",
            null,
            UnidadeMedida.Unidade,
            false,
            10m);
    }
}
