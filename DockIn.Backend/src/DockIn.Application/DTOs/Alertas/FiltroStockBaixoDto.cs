namespace DockIn.Application.Dtos.Alertas;

public sealed record FiltroStockBaixoDto
{
    public long? ArtigoId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
