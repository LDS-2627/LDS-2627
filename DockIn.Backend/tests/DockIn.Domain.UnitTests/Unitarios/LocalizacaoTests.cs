using DockIn.Domain.Exceptions;
namespace Domain.Tests;

using DockIn.Domain.Models;
using Xunit;

public class LocalizacaoTests
{
    [Fact]
    public void CriarLocalizacao_ComDadosValidos_DeveInicializarComSucesso()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");

        Assert.Equal(1, localizacao.ArmazemId);
        Assert.Equal("A-01", localizacao.Codigo);
        Assert.Equal("Rack", localizacao.Tipo);
        Assert.True(localizacao.Ativo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CriarLocalizacao_ComArmazemInvalido_DeveLancarDomainException(int armazemIdInvalido)
    {
        Assert.Throws<LocalizacaoInvalidaException>(() => Localizacao.Criar(armazemIdInvalido, "A-01", "Rack"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CriarLocalizacao_SemCodigo_DeveLancarDomainException(string? codigoInvalido)
    {
        Assert.Throws<LocalizacaoInvalidaException>(() => Localizacao.Criar(1, codigoInvalido!, "Rack"));
    }

    [Fact]
    public void AlterarDados_Valido_DeveAtualizarPropriedades()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");
        localizacao.AlterarDados("B-02", "Piso");

        Assert.Equal("B-02", localizacao.Codigo);
        Assert.Equal("Piso", localizacao.Tipo);
    }

    [Fact]
    public void InativarEAtivar_DeveAlterarEstado()
    {
        var localizacao = Localizacao.Criar(1, "A-01", "Rack");
        Assert.True(localizacao.Ativo);

        localizacao.Inativar();
        Assert.False(localizacao.Ativo);

        localizacao.Ativar();
        Assert.True(localizacao.Ativo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TipoVazioRecusadoSemAlteracoes(string? tipo)
    {
        Assert.Throws<LocalizacaoInvalidaException>(() => Localizacao.Criar(1, "A", tipo!));
        var localizacao = Localizacao.Criar(1, "A", "Rack");
        Assert.Throws<LocalizacaoInvalidaException>(() => localizacao.AlterarDados("B", tipo!));
        Assert.Equal("A", localizacao.Codigo);
        Assert.Equal("Rack", localizacao.Tipo);
    }

    [Fact]
    public void CodigoPreservaMaiusculasEMinusculas()
    {
        var localizacao = Localizacao.Criar(1, " a-01 ", " Rack ");
        Assert.Equal("a-01", localizacao.Codigo);
        Assert.Equal("Rack", localizacao.Tipo);
    }
}
