namespace DockIn.Application.Dtos.Artigos;

public sealed record FiltroArtigosDto(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);