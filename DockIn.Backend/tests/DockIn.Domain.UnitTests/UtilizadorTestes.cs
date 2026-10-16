using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;

namespace DockIn.Domain.UnitTests;

public class UtilizadorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Criar_NormalizaDadosEAtivaConta(bool comHash)
    {
        var user = comHash
            ? Utilizador.Criar(" Ana ", " ANA@DockIn.Local ", "hash", Perfil.Operador)
            : Utilizador.Criar(" Ana ", " ANA@DockIn.Local ", Perfil.Operador);
        
        Assert.Equal("Ana", user.Nome);
        Assert.Equal("ana@dockin.local", user.EmailNormalizado);
        Assert.True(user.Ativo);
        Assert.Equal(Perfil.Operador, user.Perfil);
        Assert.Equal(comHash ? "hash" : "", user.PasswordHash);
    }

    [Theory]
    [InlineData(true, "", "ana@dockin.local")]
    [InlineData(true, "Ana", " ")]
    [InlineData(false, " ", "ana@dockin.local")]
    [InlineData(false, "Ana", "")]
    public void Criar_DadosVazios_Recusa(bool comHash, string nome, string email)
    {
        Assert.Throws<ArgumentException>(() => comHash
            ? Utilizador.Criar(nome, email, "hash", Perfil.Operador)
            : Utilizador.Criar(nome, email, Perfil.Operador));
    }

    [Fact]
    public void Criar_HashVazia_Recusa()
    {
        Assert.Throws<ArgumentException>(() => Utilizador.Criar("Ana", "ana@dockin.local", " ", Perfil.Operador));
    }

    [Fact]
    public void Criar_PerfilInvalido_Recusa()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Utilizador.Criar("Ana", "ana@dockin.local", (Perfil)999));
    }

    [Fact]
    public void AlterarDados_NormalizaEPreservaHashPerfilEEstado()
    {
        var user = Conta();
        
        user.Desativar();
        user.AlterarDados(" Maria ", " MARIA@dockin.local ");
        
        Assert.Equal("Maria", user.Nome);
        Assert.Equal("maria@dockin.local", user.EmailNormalizado);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal(Perfil.Operador, user.Perfil);
        Assert.False(user.Ativo);
    }

    [Theory]
    [InlineData("", "nova@dockin.local")]
    [InlineData("Nova", " ")]
    public void AlterarDados_Invalidos_PreservaConta(string nome, string email)
    {
        var user = Conta();
        
        Assert.Throws<ArgumentException>(() => user.AlterarDados(nome, email));
        Assert.Equal("Ana", user.Nome);
        Assert.Equal("ana@dockin.local", user.EmailNormalizado);
    }

    [Fact]
    public void Perfil_AtualizaERecusaValorInvalidoSemAlterar()
    {
        var user = Conta();
        
        user.AtribuirPerfil(Perfil.GestorStock);
        
        Assert.Throws<ArgumentOutOfRangeException>(() => user.AtribuirPerfil((Perfil)999));
        Assert.Equal(Perfil.GestorStock, user.Perfil);
    }

    [Fact]
    public void Hash_AtualizaERecusaVaziaSemApagarAnterior()
    {
        var user = Conta();
       
        user.SetPasswordHash("nova-hash");
        
        Assert.Throws<ArgumentException>(() => user.SetPasswordHash(" "));
        Assert.Equal("nova-hash", user.PasswordHash);
    }

    [Fact]
    public void DesativarEReativar_PreservaDados()
    {
        var user = Conta();
        
        user.Desativar();
        
        Assert.False(user.Ativo);
        
        user.Ativar();
        
        Assert.True(user.Ativo);
        Assert.Equal("Ana", user.Nome);
        Assert.Equal("hash", user.PasswordHash);
    }

    private static Utilizador Conta()
    {
        return Utilizador.Criar("Ana", "ana@dockin.local", "hash", Perfil.Operador);
    }
}