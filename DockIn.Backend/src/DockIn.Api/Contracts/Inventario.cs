using System.ComponentModel.DataAnnotations;
using System.Globalization;
using DockIn.Application.Models.Consultas;

namespace DockIn.Api.Contracts;

public sealed record FiltroInventarioPedido
{
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? ArmazemId { get; init; }
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? LocalizacaoId { get; init; }
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? ArtigoId { get; init; }
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string? LoteId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;

    public FiltroInventario ToDto() => new()
    {
        ArmazemId = ArmazemId is null ? null : Contratos.Id(ArmazemId),
        LocalizacaoId = LocalizacaoId is null ? null : Contratos.Id(LocalizacaoId),
        ArtigoId = ArtigoId is null ? null : Contratos.Id(ArtigoId),
        LoteId = LoteId is null ? null : Contratos.Id(LoteId),
        Pesquisa = Pesquisa,
        NumeroPagina = NumeroPagina,
        TamanhoPagina = TamanhoPagina
    };
}

public sealed record InventarioExistenciaResposta(
    string StockLocalizacaoId, string ArmazemId, string LocalizacaoId, string CodigoLocalizacao,
    bool LocalizacaoAtiva, string ArtigoId, string NomeArtigo, string LoteId, string ReferenciaLote,
    DateOnly? Validade, string Unidade, string Quantidade, string Versao);

public static class ContratosInventario
{
    public static PaginaResposta<InventarioExistenciaResposta> ToResposta(this PaginaPesquisa<PesquisaExistenciaResultado> pagina)
        => new(pagina.Itens.Select(e => new InventarioExistenciaResposta(
            Texto(e.StockLocalizacaoId), Texto(e.ArmazemId), Texto(e.LocalizacaoId), e.CodigoLocalizacao,
            e.LocalizacaoAtiva, Texto(e.ArtigoId), e.NomeArtigo, Texto(e.LoteId), e.ReferenciaLote,
            e.Validade, e.Unidade.ToString(), e.Quantidade.ToString("0.###", CultureInfo.InvariantCulture),
            Texto(e.Versao))).ToArray(), pagina.NumeroPagina, pagina.TamanhoPagina, Texto(pagina.Total));

    private static string Texto(long valor) => valor.ToString(CultureInfo.InvariantCulture);
}
