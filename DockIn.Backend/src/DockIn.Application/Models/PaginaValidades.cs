namespace DockIn.Application.Models.Consultas;

public sealed record PaginaValidades(
    IReadOnlyList<ValidadeResultado> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    long Total,
    DateOnly DataReferencia,
    int AntecedenciaDias,
    bool IncluirExpirados,
    bool IncluirQuantidadeZero);
