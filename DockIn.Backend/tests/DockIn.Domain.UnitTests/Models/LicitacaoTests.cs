using System.Globalization;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Domain.UnitTests.Models;

public class LicitacaoTests
{
    private static readonly DateTimeOffset DataCriacao =
        new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Criar_ComDadosValidos_ConservaDadosEEstadoAberto()
    {
        var prazoSubmissao = DataCriacao.AddDays(1);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Quilograma,
            12.500m,
            7,
            DataCriacao,
            prazoSubmissao);

        Assert.Equal(5L, licitacao.ArtigoId);
        Assert.Equal(12.500m, licitacao.QuantidadePretendida);
        Assert.Equal(7L, licitacao.CriadaPorId);
        Assert.Equal(DataCriacao, licitacao.DataCriacao);
        Assert.Equal(prazoSubmissao, licitacao.PrazoSubmissao);
        Assert.Equal(EstadoLicitacao.Aberto, licitacao.Estado);
    }

    [Theory]
    [InlineData(0, 7)]
    [InlineData(-1, 7)]
    [InlineData(5, 0)]
    [InlineData(5, -1)]
    public void Criar_ComIdentificadorInvalido_Rejeita(
        long artigoId,
        long criadaPorId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Licitacao.Criar(
                artigoId,
                UnidadeMedida.Unidade,
                1m,
                criadaPorId,
                DataCriacao,
                DataCriacao.AddDays(1)));
    }

    [Theory]
    [InlineData(UnidadeMedida.Unidade, "0")]
    [InlineData(UnidadeMedida.Quilograma, "-0.001")]
    [InlineData(UnidadeMedida.Unidade, "1.5")]
    [InlineData(UnidadeMedida.Caixa, "2.25")]
    [InlineData(UnidadeMedida.Quilograma, "0.0001")]
    [InlineData(UnidadeMedida.Litro, "1.1234")]
    [InlineData(UnidadeMedida.Quilograma, "1000000000000000")]
    public void Criar_ComQuantidadeInvalida_Rejeita(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            CultureInfo.InvariantCulture);

        Assert.ThrowsAny<ArgumentException>(() =>
            Licitacao.Criar(
                5,
                unidade,
                quantidade,
                7,
                DataCriacao,
                DataCriacao.AddDays(1)));
    }

    [Theory]
    [InlineData(UnidadeMedida.Unidade, "1")]
    [InlineData(UnidadeMedida.Caixa, "1")]
    [InlineData(UnidadeMedida.Quilograma, "0.001")]
    [InlineData(UnidadeMedida.Litro, "0.001")]
    [InlineData(UnidadeMedida.Unidade, "999999999999999")]
    [InlineData(UnidadeMedida.Quilograma, "999999999999999.999")]
    public void Criar_ComQuantidadeValida_ConservaValor(
        UnidadeMedida unidade,
        string valor)
    {
        decimal quantidade = decimal.Parse(
            valor,
            CultureInfo.InvariantCulture);

        var licitacao = Licitacao.Criar(
            5,
            unidade,
            quantidade,
            7,
            DataCriacao,
            DataCriacao.AddDays(1));

        Assert.Equal(quantidade, licitacao.QuantidadePretendida);
    }

    [Fact]
    public void Criar_ComUnidadeInvalida_Rejeita()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Licitacao.Criar(
                5,
                (UnidadeMedida)int.MaxValue,
                1m,
                7,
                DataCriacao,
                DataCriacao.AddDays(1)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Criar_ComPrazoNaoPosteriorACriacao_Rejeita(
        int diferencaSegundos)
    {
        var prazoSubmissao =
            DataCriacao.AddSeconds(diferencaSegundos);

        Assert.Throws<ArgumentException>(() =>
            Licitacao.Criar(
                5,
                UnidadeMedida.Unidade,
                1m,
                7,
                DataCriacao,
                prazoSubmissao));
    }

    [Fact]
    public void Criar_ComPrazoUmSegundoDepois_Aceita()
    {
        var prazoSubmissao = DataCriacao.AddSeconds(1);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Unidade,
            1m,
            7,
            DataCriacao,
            prazoSubmissao);

        Assert.Equal(prazoSubmissao, licitacao.PrazoSubmissao);
    }

    [Fact]
    public void Criar_ComInstantesNoutroOffset_ConservaEmUtc()
    {
        var dataComOffset = DataCriacao.ToOffset(
            TimeSpan.FromHours(1));

        var prazoComOffset = DataCriacao.AddHours(1).ToOffset(
            TimeSpan.FromHours(2));

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Unidade,
            1m,
            7,
            dataComOffset,
            prazoComOffset);

        Assert.Equal(DataCriacao, licitacao.DataCriacao);
        Assert.Equal(
            DataCriacao.AddHours(1),
            licitacao.PrazoSubmissao);
        Assert.Equal(TimeSpan.Zero, licitacao.DataCriacao.Offset);
        Assert.Equal(TimeSpan.Zero, licitacao.PrazoSubmissao.Offset);
    }
}