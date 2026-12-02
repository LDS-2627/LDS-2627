namespace DockIn.Api.Contratos.Localizacoes;

// GET /armazens/{armazemId}/localizacoes. O armazém vem da rota, por isso não há filtro de armazém na query.
public sealed record ListarLocalizacoesArmazemRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    bool? Ativa = null);
