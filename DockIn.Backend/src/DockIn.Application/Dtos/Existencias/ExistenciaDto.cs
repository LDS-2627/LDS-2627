namespace DockIn.Application.Dtos.Existencias;

public record ExistenciaDto(
    long StockLocalizacaoId, long ArtigoId, string NomeArtigo, bool ArtigoAtivo,
    long LoteId, string ReferenciaLote, DateOnly? Validade, bool Expirado,
    decimal Quantidade, string Unidade, long Versao);
