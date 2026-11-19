namespace DockIn.Api.Contratos.Licitacoes;

public sealed record EncerrarLicitacaoRequest(
    string Justificacao,
    long? PropostaSelecionadaId = null);
