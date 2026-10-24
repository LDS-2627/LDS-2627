using System.Globalization;
using System.Text.RegularExpressions;
using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.DTOs;

namespace DockIn.Api.Contracts;

public sealed record ExistenciaResposta(
    string StockLocalizacaoId,
    string ArtigoId,
    string NomeArtigo,
    bool ArtigoAtivo,
    string LoteId,
    string ReferenciaLote,
    DateOnly? Validade,
    bool Expirado,
    string Quantidade,
    string Unidade,
    string Versao);

public sealed record LocalizacaoStockResposta(
    string LocalizacaoId,
    string ArmazemId,
    string Codigo,
    string Tipo,
    bool Ativa,
    bool TemStock,
    bool TemRegistos,
    IReadOnlyList<ExistenciaResposta> Existencias);

public sealed record AdjacenciasStockResposta(
    string LocalizacaoOrigemId,
    string ArmazemId,
    string CodigoOrigem,
    bool OrigemAtiva,
    IReadOnlyList<LocalizacaoStockResposta> Adjacentes);

public record CriarLocalizacaoPedido(string ArmazemId, string Codigo, string Tipo);

public record AlterarLocalizacaoPedido(string Codigo, string Tipo);

public record EstadoLocalizacaoPedido(bool? Ativa);

public record LocalizacaoResposta(string Id, string ArmazemId, string Codigo, string Tipo, bool Ativa);

public record LigacaoResposta(string ArmazemId, string LocalizacaoAId, string LocalizacaoBId);

public record PaginaResposta<T>(IReadOnlyList<T> Itens, int NumeroPagina, int TamanhoPagina, string Total);

public sealed record RegistarSaidaPedido(string LocalizacaoId, string LoteId, string Quantidade);

public sealed record MovimentoResposta(
    string Id,
    string StockLocalizacaoId,
    string UtilizadorId,
    string Tipo,
    string QuantidadeResultante,
    string? Justificacao,
    string Data);

public static class Contratos
{
    public static LocalizacaoStockResposta ToResposta(this LocalizacaoExistenciasDto dto)
        => new(Texto(dto.LocalizacaoId), Texto(dto.ArmazemId), dto.Codigo, dto.Tipo, dto.Ativa,
            dto.TemStock, dto.TemRegistos, dto.Existencias.Select(e => new ExistenciaResposta(
                    Texto(e.StockLocalizacaoId), Texto(e.ArtigoId), e.NomeArtigo, e.ArtigoAtivo,
                    Texto(e.LoteId), e.ReferenciaLote, e.Validade, e.Expirado,
                    e.Quantidade.ToString("0.###", CultureInfo.InvariantCulture), e.Unidade, Texto(e.Versao)))
                .ToArray());

    public static AdjacenciasStockResposta ToResposta(this AdjacenciasExistenciasDto dto)
        => new(Texto(dto.LocalizacaoOrigemId), Texto(dto.ArmazemId), dto.CodigoOrigem,
            dto.OrigemAtiva, dto.Adjacentes.Select(ToResposta)
                .ToArray());

    public static RegistarSaidaDto ToDto(this RegistarSaidaPedido pedido)
        => new(Quantidade(pedido.Quantidade), Id(pedido.LoteId), Id(pedido.LocalizacaoId));

    public static MovimentoResposta ToResposta(this MovimentoStockDto movimento)
        => new(Texto(movimento.OperacaoStockId), Texto(movimento.StockLocalizacaoId), Texto(movimento.UtilizadorId),
            movimento.Tipo.ToString(), movimento.QuantidadeResultante.ToString("0.###", CultureInfo.InvariantCulture),
            movimento.Justificacao,
            movimento.Data.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture));

    private static string Texto(long value) => value.ToString(CultureInfo.InvariantCulture);

    // Só valida o formato (400); o sinal e a precisão da unidade são regras do domínio (422).
    public static decimal Quantidade(string? valor)
    {
        if (valor is null || !Regex.IsMatch(valor, "^-?[0-9]+(?:\\.[0-9]+)?$") ||
            !decimal.TryParse(valor, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var quantidade))
            throw new ArgumentException("A quantidade deve ser uma string decimal sem separadores de milhares.");
        return quantidade;
    }

    public static long Id(string? valor)
    {
        if (string.IsNullOrEmpty(valor) || !valor.All(c => c is >= '0' and <= '9') ||
            !long.TryParse(valor, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
            throw new ArgumentException("O identificador deve ser uma string com um inteiro positivo.");
        return id;
    }

    public static LocalizacaoResposta Resposta(this LocalizacaoDto l) => new(
        l.LocalizacaoId.ToString(CultureInfo.InvariantCulture), l.ArmazemId.ToString(CultureInfo.InvariantCulture),
        l.Codigo, l.Tipo, l.Ativo);

    public static LigacaoResposta Resposta(this LigacaoDto l) => new(l.ArmazemId.ToString(CultureInfo.InvariantCulture),
        l.LocalizacaoAId.ToString(CultureInfo.InvariantCulture),
        l.LocalizacaoBId.ToString(CultureInfo.InvariantCulture));
}