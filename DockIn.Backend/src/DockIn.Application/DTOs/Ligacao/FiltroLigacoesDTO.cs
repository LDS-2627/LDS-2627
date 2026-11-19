namespace DockIn.Application.DTOs.Ligacao;

public sealed record FiltroLigacoesDTO(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    long? ArmazemId = null);
