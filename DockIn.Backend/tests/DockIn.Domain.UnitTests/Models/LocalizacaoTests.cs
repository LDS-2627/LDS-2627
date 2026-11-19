using DockIn.Domain.Exceptions;
namespace DockIn.Domain.UnitTests.Models;

using DockIn.Domain.Models;
using FluentAssertions;
using Xunit;

public class LocalizacaoTests
{
    [Trait("TestCase", "TC-UT-LOC-46007")]
    [Fact]
    public void Criar_ComDadosValidos_DeveInicializarComSucesso()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");

        localizacao.ArmazemId.Should().Be(1);
        localizacao.Codigo.Should().Be("A-01");
        localizacao.Tipo.Should().Be("Rack");
        localizacao.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-LOC-46006")]
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Criar_ComArmazemInvalido_DeveLancarDomainException(int armazemIdInvalido)
    {
        FluentActions.Invoking(() => Localizacao.Criar(armazemIdInvalido, "A-01", "Rack")).Should().ThrowExactly<LocalizacaoInvalidaException>();
    }

    [Trait("TestCase", "TC-UT-LOC-46005")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_SemCodigo_DeveLancarDomainException(string? codigoInvalido)
    {
        FluentActions.Invoking(() => Localizacao.Criar(1, codigoInvalido!, "Rack")).Should().ThrowExactly<LocalizacaoInvalidaException>();
    }

    [Trait("TestCase", "TC-UT-LOC-46004")]
    [Fact]
    public void AlterarDados_Valido_DeveAtualizarPropriedades()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");
        localizacao.AlterarDados("B-02", "Piso");

        localizacao.Codigo.Should().Be("B-02");
        localizacao.Tipo.Should().Be("Piso");
    }

    [Trait("TestCase", "TC-UT-LOC-46003")]
    [Fact]
    public void Inativar_ComReativacaoPosterior_AlteraEstado()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");
        localizacao.Ativo.Should().BeTrue();

        localizacao.Inativar();
        localizacao.Ativo.Should().BeFalse();

        localizacao.Ativar();
        localizacao.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-UT-LOC-46002")]
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AlterarDados_ComTipoVazio_RecusaSemAlterarDados(string? tipo)
    {
        FluentActions.Invoking(() => Localizacao.Criar(1, "A", tipo!)).Should().ThrowExactly<LocalizacaoInvalidaException>();
        var localizacao = Localizacao.Criar(1, "A", "Rack");
        FluentActions.Invoking(() => localizacao.AlterarDados("B", tipo!)).Should().ThrowExactly<LocalizacaoInvalidaException>();
        localizacao.Codigo.Should().Be("A");
        localizacao.Tipo.Should().Be("Rack");
    }

    [Trait("TestCase", "TC-UT-LOC-46001")]
    [Fact]
    public void Criar_ComCodigoMinusculoEEspacos_PreservaCaixaERemoveEspacos()
    {
        var localizacao = Localizacao.Criar(1, " a-01 ", " Rack ");
        localizacao.Codigo.Should().Be("a-01");
        localizacao.Tipo.Should().Be("Rack");
    }
}
