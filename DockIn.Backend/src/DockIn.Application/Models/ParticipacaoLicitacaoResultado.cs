using DockIn.Domain.Enums;

namespace DockIn.Application.Models;

// Só expõe o resultado do próprio participante, sem identificar propostas de terceiros.
public sealed record ParticipacaoLicitacaoResultado(
    long LicitacaoId,
    long ArtigoId,
    string NomeArtigo,
    UnidadeMedida Unidade,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao,
    EstadoLicitacao Estado,
    DateTimeOffset? DataEncerramento,
    string? JustificacaoEncerramento,
    bool PropostaPropriaSelecionada);
