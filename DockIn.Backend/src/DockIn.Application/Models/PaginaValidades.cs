using DockIn.Application.Models.Consultas;

namespace DockIn.Application.Models;

public sealed record PaginaValidades(
    IReadOnlyList<ValidadeResultado> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    long Total,
    DateOnly DataReferencia,
    int AntecedenciaDias,
    bool IncluirExpirados,
    bool IncluirQuantidadeZero);
