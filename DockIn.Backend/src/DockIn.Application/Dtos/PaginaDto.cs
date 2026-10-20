namespace DockIn.Application.Dtos;

public sealed record PaginaDto<T>(
    IEnumerable<T> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    string Total);