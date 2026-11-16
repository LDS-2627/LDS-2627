namespace DockIn.Api.Contratos.Movimentos;

public sealed record NovoLoteEntradaRequest(
    long ArtigoId,
    string Referencia,
    DateOnly? Validade = null);

// LoteId ou NovoLote, nunca os dois: a regra é validada no EntradaStockService.
public sealed record RegistarEntradaStockRequest(
    long LocalizacaoId,
    decimal Quantidade,
    long? LoteId = null,
    NovoLoteEntradaRequest? NovoLote = null);

public sealed record RegistarSaidaRequest(
    decimal Quantidade,
    long LoteId,
    long LocalizacaoId);

// A justificação obrigatória é validada no domínio (StockLocalizacao.Ajustar).
public sealed record RegistarAjusteRequest(
    long LocalizacaoId,
    long LoteId,
    decimal Quantidade,
    string? Justificacao,
    long VersaoObservada);

public sealed record AlocarStockRequest(
    long LoteId,
    long LocalizacaoOrigemId,
    long LocalizacaoDestinoId,
    decimal Quantidade);
