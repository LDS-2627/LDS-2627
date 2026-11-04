namespace DockIn.Application.Models.Consultas;

public sealed record PaginaPesquisa<T>(
    IReadOnlyList<T> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    long Total);