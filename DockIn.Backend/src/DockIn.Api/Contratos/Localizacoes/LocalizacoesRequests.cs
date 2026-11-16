namespace DockIn.Api.Contratos.Localizacoes;

public sealed record CriarLocalizacaoRequest(long ArmazemId, string Codigo, string Tipo);

public sealed record AlterarLocalizacaoRequest(string Codigo, string Tipo);

public sealed record AlterarEstadoLocalizacaoRequest(bool Ativa);
