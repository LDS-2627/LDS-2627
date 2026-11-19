namespace DockIn.Application.DTOs;

public sealed record FiltroUtilizadoresDTO(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);
