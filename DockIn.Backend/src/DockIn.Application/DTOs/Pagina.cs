namespace DockIn.Application.DTOs;

public sealed record Pagina<T>(
    IEnumerable<T> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    long Total);