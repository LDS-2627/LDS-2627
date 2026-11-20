namespace DockIn.Application.DTOs.Artigos;

public sealed record FiltroArtigosDTO(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);