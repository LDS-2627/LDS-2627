using DockIn.Domain.Enums;

namespace DockIn.Application.Dtos.Licitacoes;

public sealed record LicitacaoDto(
    long Id,
    long ArtigoId,
    string NomeArtigo,
    UnidadeMedida Unidade,
    decimal QuantidadePretendida,
    long CriadaPorId,
    DateTimeOffset DataCriacao,
    DateTimeOffset PrazoSubmissao,
    EstadoLicitacao Estado,
    long? EncerradaPorId = null,
    DateTimeOffset? DataEncerramento = null,
    string? JustificacaoEncerramento = null,
    long? PropostaSelecionadaId = null);
