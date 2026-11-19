namespace DockIn.Api.Contratos.Movimentos;

// LoteId ou NovoLote, nunca os dois: a regra é validada no EntradaStockService.
public sealed record RegistarEntradaStockRequest(
    long LocalizacaoId,
    decimal Quantidade,
    long? LoteId = null,
    NovoLoteEntradaRequest? NovoLote = null);
