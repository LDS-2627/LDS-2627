namespace DockIn.Api.Contratos.Utilizadores;

public sealed record ListarUtilizadoresRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);
