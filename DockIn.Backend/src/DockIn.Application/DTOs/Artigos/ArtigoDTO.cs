namespace DockIn.Application.DTOs.Artigos;

public sealed record ArtigoDTO(
    string Id,
    string Nome,
    string? Descricao,
    string Unidade,
    bool RequerValidade,
    string NivelMinimoStock,
    bool Ativo);
