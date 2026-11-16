namespace DockIn.Application.Models.Consultas;

/// <summary>
/// Critério da consulta de stock baixo (F010), construído pelo ConsultaStockBaixoService
/// a partir da entrada do caso de uso, depois de validada. É o único tipo que o repositório recebe.
/// </summary>
public sealed record CriterioStockBaixo
{
    public long? ArtigoId { get; init; }
    public string? Pesquisa { get; init; }
    public int NumeroPagina { get; init; } = 1;
    public int TamanhoPagina { get; init; } = 30;
}
