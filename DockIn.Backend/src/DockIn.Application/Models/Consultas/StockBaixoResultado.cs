using DockIn.Domain.Enums;

namespace DockIn.Application.Models.Consultas;

public sealed record StockBaixoResultado(
    long ArtigoId, string NomeArtigo, UnidadeMedida Unidade,
    decimal TotalDisponivel, decimal NivelMinimoStock);
