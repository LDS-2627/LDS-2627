namespace DockIn.Api.Contratos.Ligacoes;

public sealed record ListarLigacoesRequest(
    int NumeroPagina = 1,
    int TamanhoPagina = 30,
    long? ArmazemId = null);
