namespace DockIn.Api.Contratos.Localizacoes;

public sealed record ListarLocalizacoesRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    long? ArmazemId = null,
    bool? Ativa = null);
