namespace DockIn.Application.Models.Consultas;

public sealed record Pagina<T>(IReadOnlyList<T> Itens, int NumeroPagina, int TamanhoPagina, long Total);
