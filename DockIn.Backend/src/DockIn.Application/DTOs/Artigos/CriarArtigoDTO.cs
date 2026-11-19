namespace DockIn.Application.DTOs.Artigos;

public sealed record CriarArtigoDTO(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);
