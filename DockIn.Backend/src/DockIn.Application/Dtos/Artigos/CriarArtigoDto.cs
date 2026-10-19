namespace DockIn.Application.Dtos.Artigos;

public sealed record CriarArtigoDto(
    string? Nome,
    string? Descricao,
    string? Unidade,
    string? NivelMinimoStock);