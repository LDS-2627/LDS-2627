namespace DockIn.Application.DTOs.Licitacoes;

public sealed record EncerrarLicitacaoDTO(
    string Justificacao,
    long? PropostaSelecionadaId = null);
