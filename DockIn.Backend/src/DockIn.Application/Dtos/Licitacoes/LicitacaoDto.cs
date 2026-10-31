namespace DockIn.Application.Dtos.Licitacoes;

public sealed record LicitacaoDto(
    string Id,
    string ArtigoId,
    string QuantidadePretendida,
    string CriadaPorId,
    string DataCriacao,
    string PrazoSubmissao,
    string Estado,
    string? EncerradaPorId = null,
    string? DataEncerramento = null,
    string? JustificacaoEncerramento = null,
    string? PropostaSelecionadaId = null);
