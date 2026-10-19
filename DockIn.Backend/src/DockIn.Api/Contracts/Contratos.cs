using System.Globalization;
using DockIn.Application.Dtos.Adjacencias;
using DockIn.Application.Dtos.Existencias;

namespace DockIn.Api.Contracts;

public sealed record ExistenciaResposta(
    string StockLocalizacaoId, string ArtigoId, string NomeArtigo, bool ArtigoAtivo,
    string LoteId, string ReferenciaLote, DateOnly? Validade, bool Expirado,
    string Quantidade, string Unidade, string Versao);

public sealed record LocalizacaoStockResposta(
    string LocalizacaoId, string ArmazemId, string Codigo, string Tipo, bool Ativa,
    bool TemStock, bool TemRegistos, IReadOnlyList<ExistenciaResposta> Existencias);

public sealed record AdjacenciasStockResposta(
    string LocalizacaoOrigemId, string ArmazemId, string CodigoOrigem, bool OrigemAtiva,
    IReadOnlyList<LocalizacaoStockResposta> Adjacentes);

public static class Contratos
{
    public static LocalizacaoStockResposta ToResposta(this LocalizacaoExistenciasDto dto)
        => new(Texto(dto.LocalizacaoId), Texto(dto.ArmazemId), dto.Codigo, dto.Tipo, dto.Ativa,
            dto.TemStock, dto.TemRegistos, dto.Existencias.Select(e => new ExistenciaResposta(
                Texto(e.StockLocalizacaoId), Texto(e.ArtigoId), e.NomeArtigo, e.ArtigoAtivo,
                Texto(e.LoteId), e.ReferenciaLote, e.Validade, e.Expirado,
                e.Quantidade.ToString("0.###", CultureInfo.InvariantCulture), e.Unidade, Texto(e.Versao))).ToArray());

    public static AdjacenciasStockResposta ToResposta(this AdjacenciasExistenciasDto dto)
        => new(Texto(dto.LocalizacaoOrigemId), Texto(dto.ArmazemId), dto.CodigoOrigem,
            dto.OrigemAtiva, dto.Adjacentes.Select(ToResposta).ToArray());

    private static string Texto(long value) => value.ToString(CultureInfo.InvariantCulture);
}
