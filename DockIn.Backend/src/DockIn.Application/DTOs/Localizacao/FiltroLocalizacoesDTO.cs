namespace DockIn.Application.DTOs.Localizacao;

public sealed record FiltroLocalizacoesDTO(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    long? ArmazemId = null,
    bool? Ativa = null);
