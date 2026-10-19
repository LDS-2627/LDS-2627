using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Domain.UnitTests.Models;

public sealed class ArmazemTests
{
    [Fact]
    public void Criar_ComDadosValidos_DeveNormalizarTextosEIniciarAtivo()
    {
        var armazem = Armazem.Criar(
            "  Armazém Norte  ",
            "  Material de manutenção  ");

        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal("Material de manutenção", armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Fact]
    public void Criar_SemDescricao_DeveAceitar()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        Assert.Null(armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Criar_ComNomeInvalido_DeveRecusar(string? nome)
    {
        var erro = Assert.Throws<ArgumentException>(
            () => Armazem.Criar(nome, null));

        Assert.Equal("nome", erro.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Criar_ComDescricaoVazia_DeveRecusar(string descricao)
    {
        var erro = Assert.Throws<ArgumentException>(
            () => Armazem.Criar("Armazém Norte", descricao));

        Assert.Equal("descricao", erro.ParamName);
    }

    [Fact]
    public void Criar_ComTextosLongos_DevePreservarConteudo()
    {
        var nome = new string('N', 151);
        var descricao = new string('D', 501);

        var armazem = Armazem.Criar(nome, descricao);

        Assert.Equal(nome, armazem.Nome);
        Assert.Equal(descricao, armazem.Descricao);
    }

    [Fact]
    public void AlterarDados_ComDadosValidos_DeveAtualizarTextos()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.AlterarDados(
            "  Armazém Sul  ",
            "  Descrição atualizada  ");

        Assert.Equal("Armazém Sul", armazem.Nome);
        Assert.Equal("Descrição atualizada", armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Fact]
    public void AlterarDados_ComDescricaoNula_DeveRemoverDescricao()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.AlterarDados("Armazém Norte", null);

        Assert.Null(armazem.Descricao);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterarDados_ComNomeInvalido_DevePreservarDados(
        string? nome)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var erro = Assert.Throws<ArgumentException>(
            () => armazem.AlterarDados(nome, "Nova descrição"));

        Assert.Equal("nome", erro.ParamName);
        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal("Descrição inicial", armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterarDados_ComDescricaoInvalida_DevePreservarDados(
        string descricao)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var erro = Assert.Throws<ArgumentException>(
            () => armazem.AlterarDados("Novo nome", descricao));

        Assert.Equal("descricao", erro.ParamName);
        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal("Descrição inicial", armazem.Descricao);
        Assert.True(armazem.Ativo);
    }

    [Fact]
    public void Inativar_DevePreservarDadosEPermitirReativacao()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.Inativar();

        Assert.False(armazem.Ativo);
        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal("Descrição inicial", armazem.Descricao);

        armazem.Ativar();

        Assert.True(armazem.Ativo);
        Assert.Equal("Armazém Norte", armazem.Nome);
        Assert.Equal("Descrição inicial", armazem.Descricao);
    }

    [Fact]
    public void AlterarDados_QuandoInativo_DeveManterEstadoInativo()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);
        armazem.Inativar();

        armazem.AlterarDados("Armazém Sul", "Dados atualizados");

        Assert.Equal("Armazém Sul", armazem.Nome);
        Assert.Equal("Dados atualizados", armazem.Descricao);
        Assert.False(armazem.Ativo);
    }
}