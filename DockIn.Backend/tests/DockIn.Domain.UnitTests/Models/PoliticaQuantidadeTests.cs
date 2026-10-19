
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Domain.UnitTests.Models;

public class PoliticaQuantidadeTests
{
    [Theory]
    [InlineData(UnidadeMedida.Unidade, 0)]
    [InlineData(UnidadeMedida.Caixa, 0)]
    [InlineData(UnidadeMedida.Quilograma, 3)]
    [InlineData(UnidadeMedida.Litro, 3)]
    public void ObterCasasDecimais_DevolvePrecisaoCorreta(
        UnidadeMedida unidade,
        int esperado)
    {
        var resultado =
            PoliticaQuantidade.ObterCasasDecimais(unidade);

        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData(UnidadeMedida.Unidade, "1.5")]
    [InlineData(UnidadeMedida.Caixa, "2.25")]
    [InlineData(UnidadeMedida.Quilograma, "1.1234")]
    [InlineData(UnidadeMedida.Litro, "2.5678")]
    public void ValidarQuantidade_RejeitaPrecisaoInvalida(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            System.Globalization.CultureInfo.InvariantCulture);

        Assert.ThrowsAny<ArgumentException>(() =>
            PoliticaQuantidade.ValidarQuantidade(
                unidade, quantidade));
    }

    [Theory]
    [InlineData(UnidadeMedida.Unidade, "5")]
    [InlineData(UnidadeMedida.Caixa, "10")]
    [InlineData(UnidadeMedida.Quilograma, "1.125")]
    [InlineData(UnidadeMedida.Litro, "2.500")]
    public void ValidarQuantidade_AceitaQuantidadeValida(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            System.Globalization.CultureInfo.InvariantCulture);

        PoliticaQuantidade.ValidarQuantidade(
            unidade, quantidade);
    }
}
