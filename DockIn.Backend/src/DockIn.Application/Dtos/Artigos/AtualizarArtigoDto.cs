namespace DockIn.Application.Dtos.Artigos;

public sealed record AtualizarArtigoDto(
    string? Nome,
    string? Descricao,
    string? Unidade,
    string? NivelMinimoStock,
    bool? Ativo);