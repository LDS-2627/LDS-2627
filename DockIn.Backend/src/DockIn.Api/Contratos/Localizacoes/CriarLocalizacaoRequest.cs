namespace DockIn.Api.Contratos.Localizacoes;

public sealed record CriarLocalizacaoRequest(long ArmazemId, string Codigo, string Tipo);
