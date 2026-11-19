namespace DockIn.Api.Contratos.Consultas;

// Query de GET /alertas/validade (F009).
public sealed record ValidadesRequest
{
    public long? ArmazemId { get; init; }
    public long? LocalizacaoId { get; init; }
    public long? ArtigoId { get; init; }
    public long? LoteId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
