namespace DockIn.Application.DTOs.Existencias;

/// <summary>
/// Entrada do caso de uso de pesquisa de existências (F011). O ConsultaInventarioService valida-a
/// e constrói o FiltroInventario que o repositório recebe.
/// </summary>
public sealed record PesquisaExistenciasDTO
{
    public long? ArmazemId { get; init; }
    public long? LocalizacaoId { get; init; }
    public long? ArtigoId { get; init; }
    public long? LoteId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
