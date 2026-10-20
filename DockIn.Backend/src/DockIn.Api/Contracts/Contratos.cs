using System.Globalization;
using DockIn.Application.Dtos.Localizacao;
using DockIn.Application.Dtos.Ligacao;
using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;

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

    private static string Texto(long value) => value.ToString(CultureInfo.InvariantCulture);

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