namespace DockIn.Application.Dtos.Licitacoes;

public sealed record LicitacaoPublica(
    string Id,
    string ArtigoId,
    string NomeArtigo,
    string Unidade,
    string QuantidadePretendida,
    string PrazoSubmissao,
    string Estado);