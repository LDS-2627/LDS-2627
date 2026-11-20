namespace DockIn.Api.Contratos.Artigos;

// RequerValidade não é anulável e não tem valor por omissão: tem de vir sempre no JSON.
public sealed record CriarArtigoRequest(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);
