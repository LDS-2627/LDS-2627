using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using FluentAssertions;

namespace DockIn.Domain.UnitTests.Models;

public class UtilizadorTests
{
    [Trait("TestCase", "TC-UT-ACC-46011")]
    [Fact]
    public void Criar_ComHashEDadosValidos_NormalizaEAtivaConta()
    {
        var user = Utilizador.Criar(" Ana ", " ANA@DockIn.Local ", "hash", Perfil.Operador);

        user.Nome.Should().Be("Ana");
        user.EmailNormalizado.Should().Be("ana@dockin.local");
        user.Ativo.Should().BeTrue();
        user.Perfil.Should().Be(Perfil.Operador);
        user.PasswordHash.Should().Be("hash");
    }

    [Trait("TestCase", "TC-UT-ACC-46010")]
    [Fact]
    public void Criar_SemHashComDadosValidos_NormalizaEAtivaConta()
    {
        var user = Utilizador.Criar(" Ana ", " ANA@DockIn.Local ", Perfil.Operador);

        user.Nome.Should().Be("Ana");
        user.EmailNormalizado.Should().Be("ana@dockin.local");
        user.Ativo.Should().BeTrue();
        user.Perfil.Should().Be(Perfil.Operador);
        user.PasswordHash.Should().Be("");
    }

    [Trait("TestCase", "TC-UT-ACC-46009")]
    [Theory]
    [InlineData("", "ana@dockin.local")]
    [InlineData("Ana", " ")]
    public void Criar_ComHashEDadosVazios_Recusa(string nome, string email)
    {
        FluentActions.Invoking(() => Utilizador.Criar(nome, email, "hash", Perfil.Operador)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46008")]
    [Theory]
    [InlineData(" ", "ana@dockin.local")]
    [InlineData("Ana", "")]
    public void Criar_SemHashComDadosVazios_Recusa(string nome, string email)
    {
        FluentActions.Invoking(() => Utilizador.Criar(nome, email, Perfil.Operador)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46007")]
    [Fact]
    public void Criar_HashVazia_Recusa()
    {
        FluentActions.Invoking(() => Utilizador.Criar("Ana", "ana@dockin.local", " ", Perfil.Operador)).Should().ThrowExactly<ArgumentException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46006")]
    [Fact]
    public void Criar_PerfilInvalido_Recusa()
    {
        FluentActions.Invoking(() => Utilizador.Criar("Ana", "ana@dockin.local", (Perfil)999)).Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [Trait("TestCase", "TC-UT-ACC-46005")]
    [Fact]
    public void AlterarDados_ComDadosValidos_NormalizaEPreservaHashPerfilEEstado()
    {
        var user = Conta();

        user.Desativar();
        user.AlterarDados(" Maria ", " MARIA@dockin.local ");

        user.Nome.Should().Be("Maria");
        user.EmailNormalizado.Should().Be("maria@dockin.local");
        user.PasswordHash.Should().Be("hash");
        user.Perfil.Should().Be(Perfil.Operador);
        user.Ativo.Should().BeFalse();
    }

    [Trait("TestCase", "TC-UT-ACC-46004")]
    [Theory]
    [InlineData("", "nova@dockin.local")]
    [InlineData("Nova", " ")]
    public void AlterarDados_Invalidos_PreservaConta(string nome, string email)
    {
        var user = Conta();

        FluentActions.Invoking(() => user.AlterarDados(nome, email)).Should().ThrowExactly<ArgumentException>();
        user.Nome.Should().Be("Ana");
        user.EmailNormalizado.Should().Be("ana@dockin.local");
    }

    [Trait("TestCase", "TC-UT-ACC-46003")]
    [Fact]
    public void AtribuirPerfil_ComValorValidoEInvalido_AtualizaERecusaSemAlterar()
    {
        var user = Conta();

        user.AtribuirPerfil(Perfil.GestorStock);

        FluentActions.Invoking(() => user.AtribuirPerfil((Perfil)999)).Should().ThrowExactly<ArgumentOutOfRangeException>();
        user.Perfil.Should().Be(Perfil.GestorStock);
    }

    [Trait("TestCase", "TC-UT-ACC-46002")]
    [Fact]
    public void SetPasswordHash_ComValorValidoEVazio_AtualizaERecusaSemApagarAnterior()
    {
        var user = Conta();

        user.SetPasswordHash("nova-hash");

        FluentActions.Invoking(() => user.SetPasswordHash(" ")).Should().ThrowExactly<ArgumentException>();
        user.PasswordHash.Should().Be("nova-hash");
    }

    [Trait("TestCase", "TC-UT-ACC-46001")]
    [Fact]
    public void Desativar_ComReativacaoPosterior_PreservaDados()
    {
        var user = Conta();

        user.Desativar();

        user.Ativo.Should().BeFalse();

        user.Ativar();

        user.Ativo.Should().BeTrue();
        user.Nome.Should().Be("Ana");
        user.PasswordHash.Should().Be("hash");
    }

    private static Utilizador Conta()
    {
        return Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
    }
}