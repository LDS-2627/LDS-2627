namespace DockIn.Application.Models;

public record ExistenciaResultado(
    long StockLocalizacaoId,
    long LocalizacaoId,
    long ArtigoId,
    string NomeArtigo,
    bool ArtigoAtivo,
    long LoteId,
    string ReferenciaLote,
    DateOnly? Validade,
    decimal Quantidade,
    string Unidade,
    long Versao);