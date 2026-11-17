namespace DockIn.Api.Contratos.Artigos;

public sealed record AtualizarArtigoRequest(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);
