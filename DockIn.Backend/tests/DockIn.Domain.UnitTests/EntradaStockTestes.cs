using DockIn.Domain.Entidades;
namespace DockIn.Domain.UnitTests;

public class EntradaStockTestes
{
    [Theory]
    [InlineData("Unidade", 0)]
    [InlineData("Caixa", -1)]
    [InlineData("Unidade", 1.5)]
    [InlineData("Litro", 0.0001)]
    public void QuantidadeInvalida_DeveRecusar(string unidade, double valor) =>
        Assert.Throws<ArgumentException>(() => EntradaStock.ValidarQuantidade(unidade, (decimal)valor));

    [Fact]
    public void Somar_NaoPodeUltrapassarLimite() => Assert.Throws<ArgumentException>(() =>
        EntradaStock.Somar("Unidade", EntradaStock.LimiteQuantidade - 1, 1));

    [Fact]
    public void Somar_ConservaPrecisaoSemArredondar() =>
        Assert.Equal(1.235m, EntradaStock.Somar("Quilograma", 1.234m, 0.001m));

    [Fact]
    public void Validade_RecusaAusenteEExpiradaMasAceitaHoje()
    {
        var hoje = new DateOnly(2026, 10, 16);
        Assert.Throws<ArgumentException>(() => EntradaStock.ValidarValidade(null, true, hoje));
        Assert.Throws<ArgumentException>(() => EntradaStock.ValidarValidade(hoje.AddDays(-1), false, hoje));
        EntradaStock.ValidarValidade(hoje, true, hoje);
    }
}
