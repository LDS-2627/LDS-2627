namespace DockIn.Application.DTOs.Artigos;

public sealed record AtualizarArtigoDTO(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);
