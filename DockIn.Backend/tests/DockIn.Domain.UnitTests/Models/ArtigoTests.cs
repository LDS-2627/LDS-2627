
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Domain.UnitTests.Models;

public class ArtigoTests
{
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

        Assert.Equal("Parafuso", artigo.Nome);
        Assert.Equal("Parafuso de aço", artigo.Descricao);
        Assert.Equal(UnidadeMedida.Unidade, artigo.Unidade);
        Assert.Equal(requerValidade, artigo.RequerValidade);
        Assert.Equal(10m, artigo.NivelMinimoStock);
        Assert.True(artigo.Ativo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ComNomeInvalido_LancaExcecao(string? nome)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            Artigo.Criar(
                nome!,
                null,
                UnidadeMedida.Unidade,
                false,
                10m));
    }

    [Fact]
    public void Criar_ComMinimoNegativo_LancaExcecao()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            Artigo.Criar(
                "Parafuso",
                null,
                UnidadeMedida.Unidade,
                false,
                -1m));
    }

    [Fact]
    public void AlterarDados_ComNomeValido_AtualizaDados()
    {
        var artigo = CriarArtigo();

        artigo.AlterarDados(
            "Porca",
            "Porca metálica");

        Assert.Equal("Porca", artigo.Nome);
        Assert.Equal("Porca metálica", artigo.Descricao);
    }

    [Fact]
    public void DefinirMinimo_ComQuantidadeValida_AtualizaMinimo()
    {
        var artigo = CriarArtigo();

        artigo.DefinirMinimo(25m);

        Assert.Equal(25m, artigo.NivelMinimoStock);
    }

    [Fact]
    public void DefinirMinimo_ComQuantidadeInvalida_NaoAlteraMinimo()
    {
        var artigo = CriarArtigo();

        Assert.ThrowsAny<ArgumentException>(() =>
            artigo.DefinirMinimo(-1m));

        Assert.Equal(10m, artigo.NivelMinimoStock);
    }

    [Fact]
    public void AlterarUnidade_ComMinimoCompativel_AlteraUnidade()
    {
        var artigo = CriarArtigo();

        artigo.AlterarUnidade(UnidadeMedida.Caixa);

        Assert.Equal(UnidadeMedida.Caixa, artigo.Unidade);
    }

    [Fact]
    public void AlterarExigenciaValidade_AtualizaIndicador()
    {
        var artigo = CriarArtigo();

        artigo.AlterarExigenciaValidade(true);
        Assert.True(artigo.RequerValidade);

        artigo.AlterarExigenciaValidade(false);
        Assert.False(artigo.RequerValidade);
    }

    [Fact]
    public void Desativar_ArtigoAtivo_FicaInativo()
    {
        var artigo = CriarArtigo();

        artigo.Desativar();

        Assert.False(artigo.Ativo);
    }

    [Fact]
    public void Ativar_ArtigoInativo_FicaAtivo()
    {
        var artigo = CriarArtigo();

        artigo.Desativar();
        artigo.Ativar();

        Assert.True(artigo.Ativo);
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
