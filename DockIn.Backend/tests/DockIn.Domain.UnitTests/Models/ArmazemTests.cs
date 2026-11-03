using DockIn.Domain.Models;
using Xunit;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public sealed class ArmazemTests
{
    [Trait("TestCase", "TC-UT-ARM-46011")]
    [Fact]
    public void Criar_ComDadosValidos_DeveNormalizarTextosEIniciarAtivo()
    {
        var armazem = Armazem.Criar(
            "  Armazém Norte  ",
            "  Material de manutenção  ");

        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be("Material de manutenção");
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46010")]
    [Fact]
    public void Criar_SemDescricao_DeveAceitar()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);

        armazem.Descricao.Should().BeNull();
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46009")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Criar_ComNomeInvalido_DeveRecusar(string? nome)
    {
        var erro = FluentActions.Invoking(() => Armazem.Criar(nome, null)).Should().ThrowExactly<ArgumentException>().Which;

        erro.ParamName.Should().Be("nome");
    }

    [Trait("TestCase", "TC-UT-ARM-46008")]
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Criar_ComDescricaoVazia_DeveRecusar(string descricao)
    {
        var erro = FluentActions.Invoking(() => Armazem.Criar("Armazém Norte", descricao)).Should().ThrowExactly<ArgumentException>().Which;

        erro.ParamName.Should().Be("descricao");
    }

    [Trait("TestCase", "TC-UT-ARM-46007")]
    [Fact]
    public void Criar_ComTextosLongos_DevePreservarConteudo()
    {
        var nome = new string('N', 151);
        var descricao = new string('D', 501);

        var armazem = Armazem.Criar(nome, descricao);

        armazem.Nome.Should().Be(nome);
        armazem.Descricao.Should().Be(descricao);
    }

    [Trait("TestCase", "TC-UT-ARM-46006")]
    [Fact]
    public void AlterarDados_ComDadosValidos_DeveAtualizarTextos()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.AlterarDados(
            "  Armazém Sul  ",
            "  Descrição atualizada  ");

        armazem.Nome.Should().Be("Armazém Sul");
        armazem.Descricao.Should().Be("Descrição atualizada");
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46005")]
    [Fact]
    public void AlterarDados_ComDescricaoNula_DeveRemoverDescricao()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.AlterarDados("Armazém Norte", null);

        armazem.Descricao.Should().BeNull();
    }

    [Trait("TestCase", "TC-UT-ARM-46004")]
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

        var erro = FluentActions.Invoking(() => armazem.AlterarDados(nome, "Nova descrição")).Should().ThrowExactly<ArgumentException>().Which;

        erro.ParamName.Should().Be("nome");
        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be("Descrição inicial");
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46003")]
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterarDados_ComDescricaoInvalida_DevePreservarDados(
        string descricao)
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        var erro = FluentActions.Invoking(() => armazem.AlterarDados("Novo nome", descricao)).Should().ThrowExactly<ArgumentException>().Which;

        erro.ParamName.Should().Be("descricao");
        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be("Descrição inicial");
        armazem.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-ARM-46002")]
    [Fact]
    public void Inativar_ComDadosRegistados_PreservaDadosEPermiteReativacao()
    {
        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Descrição inicial");

        armazem.Inativar();

        armazem.Ativo.Should().BeFalse();
        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be("Descrição inicial");

        armazem.Ativar();

        armazem.Ativo.Should().BeTrue();
        armazem.Nome.Should().Be("Armazém Norte");
        armazem.Descricao.Should().Be("Descrição inicial");
    }

    [Trait("TestCase", "TC-UT-ARM-46001")]
    [Fact]
    public void AlterarDados_QuandoInativo_DeveManterEstadoInativo()
    {
        var armazem = Armazem.Criar("Armazém Norte", null);
        armazem.Inativar();

        armazem.AlterarDados("Armazém Sul", "Dados atualizados");

        armazem.Nome.Should().Be("Armazém Sul");
        armazem.Descricao.Should().Be("Dados atualizados");
        armazem.Ativo.Should().BeFalse();
    }
}