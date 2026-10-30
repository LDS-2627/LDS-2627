namespace DockIn.Application.Models;

public sealed record PaginaPropostas(
    IReadOnlyList<PropostaResultado> Itens,
    int NumeroPagina,
    int TamanhoPagina,
    long Total);