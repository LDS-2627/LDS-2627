using System.Globalization;
using System.Text.RegularExpressions;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Mappers;

public static class LicitacaoMapper
{
    public static LicitacaoPublica ParaPublica(this Licitacao licitacao, string nomeArtigo, UnidadeMedida unidade)
    {
        ArgumentNullException.ThrowIfNull(licitacao);

        return new LicitacaoPublica(
            licitacao.Id.ToString(CultureInfo.InvariantCulture),
            licitacao.ArtigoId.ToString(CultureInfo.InvariantCulture),
            nomeArtigo,
            unidade.ToString(),
            licitacao.QuantidadePretendida.ToString("0.###", CultureInfo.InvariantCulture),
            licitacao.PrazoSubmissao.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture),
            licitacao.Estado.ToString());
    }

    public static DadosCriacaoLicitacao ParaDadosCriacao(
        CriarLicitacaoDto pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);

        long artigoId = ConverterArtigoId(pedido.ArtigoId);

        decimal quantidade = ConverterQuantidade(
            pedido.QuantidadePretendida);

        DateTimeOffset prazo = ConverterPrazo(
            pedido.PrazoSubmissao);

        return new DadosCriacaoLicitacao(
            artigoId,
            quantidade,
            prazo);
    }

    public static Licitacao ParaModelo(
        long artigoId,
        UnidadeMedida unidadeArtigo,
        decimal quantidadePretendida,
        long criadaPorId,
        DateTimeOffset dataCriacao,
        DateTimeOffset prazoSubmissao)
    {
        return Licitacao.Criar(
            artigoId,
            unidadeArtigo,
            quantidadePretendida,
            criadaPorId,
            dataCriacao,
            prazoSubmissao);
    }

    public static LicitacaoDto ParaDto(this Licitacao licitacao)
    {
        ArgumentNullException.ThrowIfNull(licitacao);

        return new LicitacaoDto(
            licitacao.Id.ToString(CultureInfo.InvariantCulture),
            licitacao.ArtigoId.ToString(CultureInfo.InvariantCulture),
            licitacao.QuantidadePretendida.ToString(
                "0.###",
                CultureInfo.InvariantCulture),
            licitacao.CriadaPorId.ToString(CultureInfo.InvariantCulture),
            licitacao.DataCriacao.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                CultureInfo.InvariantCulture),
            licitacao.PrazoSubmissao.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                CultureInfo.InvariantCulture),
            licitacao.Estado.ToString(),
            licitacao.EncerradaPorId?.ToString(CultureInfo.InvariantCulture),
            licitacao.DataEncerramento?.UtcDateTime.ToString(
                "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
                CultureInfo.InvariantCulture),
            licitacao.JustificacaoEncerramento,
            licitacao.PropostaSelecionadaId?.ToString(CultureInfo.InvariantCulture));
    }

    private static long ConverterArtigoId(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) ||
            !long.TryParse(
                valor,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out long artigoId) ||
            artigoId <= 0)
        {
            throw new ArgumentException(
                "O identificador do artigo deve ser uma string " +
                "com um número inteiro positivo.",
                nameof(valor));
        }

        return artigoId;
    }

    private static decimal ConverterQuantidade(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) ||
            !Regex.IsMatch(
                valor,
                @"\A[0-9]+(?:\.[0-9]{1,3})?\z") ||
            !decimal.TryParse(
                valor,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out decimal quantidade))
        {
            throw new PedidoInvalidoException(
                "A quantidade pretendida deve ser um número " +
                "com ponto decimal e até três casas decimais.");
        }

        return quantidade;
    }

    private static DateTimeOffset ConverterPrazo(string? valor)
    {
        string[] formatos =
        {
            "yyyy-MM-dd'T'HH:mm:ss'Z'",
            "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'"
        };

        if (string.IsNullOrWhiteSpace(valor) ||
            !DateTimeOffset.TryParseExact(
                valor,
                formatos,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out DateTimeOffset prazo))
        {
            throw new PedidoInvalidoException(
                "O prazo de submissão deve ser um instante UTC " +
                "válido, terminado em Z.");
        }

        return prazo;
    }
}
