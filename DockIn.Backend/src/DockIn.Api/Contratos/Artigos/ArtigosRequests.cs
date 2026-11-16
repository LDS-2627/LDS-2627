namespace DockIn.Api.Contratos.Artigos;

public sealed record ListarArtigosRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    string? Pesquisa = null,
    bool? Ativo = null);

// RequerValidade não é anulável e não tem valor por omissão: tem de vir sempre no JSON.
public sealed record CriarArtigoRequest(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);

public sealed record AtualizarArtigoRequest(
    string? Nome,
    string? Descricao,
    string? Unidade,
    bool RequerValidade,
    string? NivelMinimoStock);

public sealed record AlterarEstadoArtigoRequest(
    bool? Ativo);
