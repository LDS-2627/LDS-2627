using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using Xunit;

namespace DockIn.Domain.UnitTests;

public class UtilizadorTests
{
    [Fact]
    public void Criar_ComDadosValidos_DeveInstanciarComEmailNormalizadoEAtivo()
    {
        string nome = "Carlos Silva";
        string email = "  GESTOR@Dockin.Local  ";
        string hash = "$2a$11$e876sd8f76asdf..."; // Simulação de hash BCrypt
        Perfil perfil = Perfil.GestorStock;

        var utilizador = Utilizador.Criar(nome, email, hash, perfil);

        Assert.Equal("Carlos Silva", utilizador.Nome);
        Assert.Equal("gestor@dockin.local", utilizador.EmailNormalizado);
        Assert.Equal(hash, utilizador.PasswordHash);
        Assert.Equal(Perfil.GestorStock, utilizador.Perfil);
        Assert.True(utilizador.Ativo);
    }

    [Theory]
    [InlineData("", "teste@dockin.local")]
    [InlineData("   ", "teste@dockin.local")]
    [InlineData("Carlos", "")]
    [InlineData("Carlos", "   ")]
    public void Criar_ComDadosVazios_DeveLancarExcecao(string nome, string email)
    {
        Assert.Throws<ArgumentException>(() =>
            Utilizador.Criar(nome, email, "hash_valido", Perfil.Operador));
    }

    [Fact]
    public void Desativar_DeveAlterarEstadoParaInativo()
    {
        var utilizador = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);

        utilizador.Desativar();

        Assert.False(utilizador.Ativo);
    }

    [Fact]
    public void Ativar_DeveAlterarEstadoParaAtivo()
    {
        var utilizador = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
        utilizador.Desativar();

        utilizador.Ativar();

        Assert.True(utilizador.Ativo);
    }

    [Fact]
    public void AtribuirPerfil_DeveAtualizarPerfilCorretamente()
    {
        var utilizador = Utilizador.Criar("João", "joao@dockin.local", "hash", Perfil.Operador);

        utilizador.AtribuirPerfil(Perfil.GestorStock);

        Assert.Equal(Perfil.GestorStock, utilizador.Perfil);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Criar_ComHashVazia_DeveRecusar(string? hash)
    {
        Assert.Throws<ArgumentException>(() => Utilizador.Criar("Ana", "ana@dockin.local", hash!, Perfil.Operador));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public void Criar_ComPerfilInvalido_DeveRecusar(int perfil)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Utilizador.Criar("Ana", "ana@dockin.local", "hash", (Perfil)perfil));
    }

    [Fact]
    public void AtribuirPerfil_Invalido_NaoDeveAlterarConta()
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
        Assert.Throws<ArgumentOutOfRangeException>(() => user.AtribuirPerfil((Perfil)999));
        Assert.Equal(Perfil.Operador, user.Perfil);
    }

    [Fact]
    public void AlterarDados_DeveNormalizarEmailEPreservarOutrosCampos()
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
        user.Desativar();
        user.AlterarDados("  Maria  ", "  MARIA@DockIn.Local  ");
        Assert.Equal("Maria", user.Nome);
        Assert.Equal("maria@dockin.local", user.EmailNormalizado);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(Perfil.Operador, user.Perfil);
        Assert.False(user.Ativo);
    }

    [Theory]
    [InlineData(null, "novo@dockin.local")]
    [InlineData("", "novo@dockin.local")]
    [InlineData("   ", "novo@dockin.local")]
    [InlineData("Novo", null)]
    [InlineData("Novo", "")]
    [InlineData("Novo", "   ")]
    public void AlterarDados_Invalidos_NaoDeveAlterarConta(string? nome, string? email)
    {
        var user = Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
        Assert.Throws<ArgumentException>(() => user.AlterarDados(nome!, email!));
        Assert.Equal("Ana", user.Nome);
        Assert.Equal("ana@dockin.local", user.EmailNormalizado);
    }
}