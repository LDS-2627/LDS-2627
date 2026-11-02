using DockIn.Domain.Enums;

namespace DockIn.Application.Models.Consultas;

public sealed record PesquisaExistenciaResultado(
    long StockLocalizacaoId,
    long ArmazemId,
    long LocalizacaoId,
    string CodigoLocalizacao,
    bool LocalizacaoAtiva,
    long ArtigoId,
    string NomeArtigo,
    long LoteId,
    string ReferenciaLote,
    DateOnly? Validade,
    UnidadeMedida Unidade,
    decimal Quantidade,
    long Versao);
