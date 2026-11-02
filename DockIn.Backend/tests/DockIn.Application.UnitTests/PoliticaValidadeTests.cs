using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.UnitTests;

public sealed class PoliticaValidadeTests
{
    [Theory]
    [InlineData(-1, 1, true, true)]
    [InlineData(0, 1, true, false)]
    [InlineData(30, 1, true, false)]
    [InlineData(31, 1, false, false)]
    [InlineData(-1, 0, false, true)]
    [InlineData(0, 0, false, false)]
    [InlineData(10, -1, false, false)]
    public void SinalizaApenasDatasEQuantidadesPermitidas(int dias, int quantidade, bool sinalizar, bool expirado)
    {
        var politica = new PoliticaValidade { DataReferencia = new DateOnly(2026, 12, 20) };
        var validade = politica.DataReferencia.AddDays(dias);
        Assert.Equal(sinalizar, politica.Sinalizar(validade, quantidade));
        Assert.Equal(expirado, politica.Expirado(validade));
    }

    [Fact]
    public void SemValidadeNaoSinaliza()
    {
        var politica = new PoliticaValidade { DataReferencia = new DateOnly(2026, 10, 20) };

        var resultado = politica.Sinalizar(null, 10m);

        Assert.False(resultado);
    }
}
