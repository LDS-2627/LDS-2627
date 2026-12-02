namespace DockIn.Api.Contratos.Consultas;

// Query de GET /alertas/stock-baixo (F010).
public sealed record StockBaixoRequest
{
    public long? ArtigoId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
