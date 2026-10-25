namespace DockIn.Application.Dtos.Artigos;

public sealed record ArtigoDto(
    string Id,
    string Nome,
    string? Descricao,
    string Unidade,
    bool RequerValidade,
    string NivelMinimoStock,
    bool Ativo);
