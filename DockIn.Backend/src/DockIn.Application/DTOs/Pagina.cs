namespace DockIn.Application.Dtos;

public sealed record Pagina<T>(
    IEnumerable<T> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    string Total);