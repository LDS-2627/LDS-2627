namespace DockIn.Application.Dtos.Alertas;

public sealed record StockBaixoResposta(
    string ArtigoId, string NomeArtigo, string Unidade,
    string TotalDisponivel, string NivelMinimoStock);

