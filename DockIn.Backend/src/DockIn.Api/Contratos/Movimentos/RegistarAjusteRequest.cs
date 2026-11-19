namespace DockIn.Api.Contratos.Movimentos;

// A justificação obrigatória é validada no domínio (StockLocalizacao.Ajustar).
public sealed record RegistarAjusteRequest(
    long LocalizacaoId,
    long LoteId,
    decimal Quantidade,
    string? Justificacao,
    long VersaoObservada);
