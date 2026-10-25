namespace DockIn.Application.Dtos.Artigos;

public sealed record AtualizarArtigoDto(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);
