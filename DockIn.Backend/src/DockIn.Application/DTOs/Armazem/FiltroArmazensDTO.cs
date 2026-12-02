namespace DockIn.Application.DTOs.Armazem;

public sealed class FiltroArmazensDTO
{
    public int NumeroPagina { get; set; } = 1;

    public int TamanhoPagina { get; set; } = 30;

    public string? Pesquisa { get; set; }

    public bool? Ativo { get; set; }
}