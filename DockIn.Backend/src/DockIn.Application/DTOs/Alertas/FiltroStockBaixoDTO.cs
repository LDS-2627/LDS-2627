namespace DockIn.Application.DTOs.Alertas;

public sealed record FiltroStockBaixoDTO
{
    public long? ArtigoId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
