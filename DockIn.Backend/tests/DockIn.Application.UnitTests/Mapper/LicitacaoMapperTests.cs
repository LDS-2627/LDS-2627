using System.Globalization;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using Xunit;

namespace DockIn.Application.UnitTests.Mapper;

public sealed class LicitacaoMapperTests
{
    private static readonly DateTimeOffset DataCriacao =
        new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ParaModelo_ComDadosValidos_CriaLicitacaoAberta()
    {
        var prazoSubmissao = DataCriacao.AddDays(1);

        var licitacao = LicitacaoMapper.ParaModelo(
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

    [Fact]
    public void ParaModelo_ComQuantidadeZero_AplicaValidacaoDoDominio()
    {
        var erro = Assert.Throws<ArgumentOutOfRangeException>(() =>
            LicitacaoMapper.ParaModelo(
                5,
                UnidadeMedida.Unidade,
                0m,
                7,
                DataCriacao,
                DataCriacao.AddDays(1)));

        Assert.Equal("quantidadePretendida", erro.ParamName);
    }

    [Fact]
    public void ParaDto_ConservaDadosDaLicitacao()
    {
        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Quilograma,
            12.500m,
            7,
            DataCriacao,
            DataCriacao.AddDays(1));

        var dto = licitacao.ParaDto();

        Assert.Equal("5", dto.ArtigoId);
        Assert.Equal("12.5", dto.QuantidadePretendida);
        Assert.Equal("7", dto.CriadaPorId);
        Assert.Equal(
            "2026-10-20T12:00:00.0000000Z",
            dto.DataCriacao);
        Assert.Equal(
            "2026-10-21T12:00:00.0000000Z",
            dto.PrazoSubmissao);
        Assert.Equal("Aberto", dto.Estado);
    }

    [Fact]
    public void ParaDto_ComIdentificadoresMaximos_PreservaTodosOsDigitos()
    {
        var licitacao = Licitacao.Criar(
            long.MaxValue,
            UnidadeMedida.Unidade,
            1m,
            long.MaxValue,
            DataCriacao,
            DataCriacao.AddDays(1));

        var propriedadeId = typeof(Licitacao).GetProperty(
            nameof(Licitacao.Id))
            ?? throw new InvalidOperationException(
                "A propriedade Id de Licitacao não foi encontrada.");

        propriedadeId.SetValue(licitacao, long.MaxValue);

        var dto = licitacao.ParaDto();

        Assert.Equal("9223372036854775807", dto.Id);
        Assert.Equal("9223372036854775807", dto.ArtigoId);
        Assert.Equal("9223372036854775807", dto.CriadaPorId);
    }

    [Theory]
    [InlineData("pt-PT", "12.500", "12.5")]
    [InlineData("en-US", "12.500", "12.5")]
    [InlineData("pt-PT", "0.001", "0.001")]
    [InlineData(
        "pt-PT",
        "999999999999999.999",
        "999999999999999.999")]
    public void ParaDto_FormataQuantidadeSemDependerDaCultura(
        string nomeCultura,
        string valor,
        string esperado)
    {
        decimal quantidade = decimal.Parse(
            valor,
            CultureInfo.InvariantCulture);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Quilograma,
            quantidade,
            7,
            DataCriacao,
            DataCriacao.AddDays(1));

        var culturaOriginal = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo(nomeCultura);

            var dto = licitacao.ParaDto();

            Assert.Equal(esperado, dto.QuantidadePretendida);
        }
        finally
        {
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    [Fact]
    public void ParaDto_RepresentaInstantesEmUtcEPreservaFracoesDeSegundo()
    {
        var dataCriacao = new DateTimeOffset(
            2026, 10, 20, 13, 0, 0, TimeSpan.FromHours(1))
            .AddTicks(1234567);

        var prazoSubmissao = new DateTimeOffset(
            2026, 10, 21, 15, 0, 0, TimeSpan.FromHours(2))
            .AddTicks(7654321);

        var licitacao = Licitacao.Criar(
            5,
            UnidadeMedida.Unidade,
            1m,
            7,
            dataCriacao,
            prazoSubmissao);

        var dto = licitacao.ParaDto();

        Assert.Equal(
            "2026-10-20T12:00:00.1234567Z",
            dto.DataCriacao);
        Assert.Equal(
            "2026-10-21T13:00:00.7654321Z",
            dto.PrazoSubmissao);
    }

    [Fact]
    public void ParaDadosCriacao_ComPedidoValido_ConverteOsCampos()
    {
        var pedido = new CriarLicitacaoDto(
            "9223372036854775807",
            "999999999999999.999",
            "2026-10-21T12:00:00.1234567Z");

        var dados = LicitacaoMapper.ParaDadosCriacao(pedido);

        Assert.Equal(long.MaxValue, dados.ArtigoId);
        Assert.Equal(
            999999999999999.999m,
            dados.QuantidadePretendida);
        Assert.Equal(
            new DateTimeOffset(
                2026, 10, 21, 12, 0, 0, TimeSpan.Zero)
                .AddTicks(1234567),
            dados.PrazoSubmissao);
        Assert.Equal(TimeSpan.Zero, dados.PrazoSubmissao.Offset);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("9223372036854775808")]
    public void ParaDadosCriacao_ComArtigoIdInvalido_Rejeita(
        string? artigoId)
    {
        var pedido = new CriarLicitacaoDto(
            artigoId,
            "1",
            "2026-10-21T12:00:00Z");

        Assert.Throws<ArgumentException>(() =>
            LicitacaoMapper.ParaDadosCriacao(pedido));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1,5")]
    [InlineData("1e3")]
    [InlineData("0.0001")]
    [InlineData("1.00000000000000000000000000001")]
    public void ParaDadosCriacao_ComFormatoQuantidadeInvalido_Rejeita(
        string? quantidade)
    {
        var pedido = new CriarLicitacaoDto(
            "5",
            quantidade,
            "2026-10-21T12:00:00Z");

        Assert.Throws<PedidoInvalidoException>(() =>
            LicitacaoMapper.ParaDadosCriacao(pedido));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-10-21")]
    [InlineData("2026-10-21T12:00:00")]
    [InlineData("2026-10-21T12:00:00+01:00")]
    [InlineData("2026-02-30T12:00:00Z")]
    public void ParaDadosCriacao_ComFormatoPrazoInvalido_Rejeita(
        string? prazo)
    {
        var pedido = new CriarLicitacaoDto("5", "1", prazo);

        Assert.Throws<PedidoInvalidoException>(() =>
            LicitacaoMapper.ParaDadosCriacao(pedido));
    }

    [Fact]
    public void ParaDadosCriacao_EmCulturaPortuguesa_UsaPontoDecimal()
    {
        var culturaOriginal = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("pt-PT");

            var pedido = new CriarLicitacaoDto(
                "5",
                "12.500",
                "2026-10-21T12:00:00Z");

            var dados = LicitacaoMapper.ParaDadosCriacao(pedido);

            Assert.Equal(12.500m, dados.QuantidadePretendida);
        }
        finally
        {
            CultureInfo.CurrentCulture = culturaOriginal;
        }
    }

    [Fact]
    public void ParaDadosCriacao_QuantidadeZeroEPrazoPassado_ApenasConverte()
    {
        var pedido = new CriarLicitacaoDto(
            "5",
            "0",
            "2020-01-01T12:00:00Z");

        var dados = LicitacaoMapper.ParaDadosCriacao(pedido);

        Assert.Equal(0m, dados.QuantidadePretendida);
        Assert.Equal(
            new DateTimeOffset(
                2020, 1, 1, 12, 0, 0, TimeSpan.Zero),
            dados.PrazoSubmissao);
    }
}