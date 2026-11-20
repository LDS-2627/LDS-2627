namespace DockIn.Api.Contratos.Movimentos;

public sealed record AlocarStockRequest(
    long LoteId,
    long LocalizacaoOrigemId,
    long LocalizacaoDestinoId,
    decimal Quantidade);
