using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs.Licitacoes;

public sealed record LicitacaoDTO(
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
