namespace DockIn.Api.Contratos.Artigos;

public sealed record ListarArtigosRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);
