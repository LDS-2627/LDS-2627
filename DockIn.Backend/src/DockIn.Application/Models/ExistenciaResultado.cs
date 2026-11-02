namespace DockIn.Application.Models;

public record ExistenciaResultado(
    long StockLocalizacaoId,
    long ArtigoId,
    string NomeArtigo,
    bool ArtigoAtivo,
    long LoteId,
    string ReferenciaLote,
    DateOnly? Validade,
    decimal Quantidade,
    bool Expirado,
    string Unidade,
    long Versao);