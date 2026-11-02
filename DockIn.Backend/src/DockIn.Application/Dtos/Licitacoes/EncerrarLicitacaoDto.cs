namespace DockIn.Application.Dtos.Licitacoes;

public sealed record EncerrarLicitacaoDto(
    string Justificacao,
    long? PropostaSelecionadaId = null);
