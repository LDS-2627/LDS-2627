namespace DockIn.Application.Dtos.Licitacoes;

public sealed record EncerrarLicitacaoDto(
    string Justificacao,
    string? PropostaSelecionadaId = null,
    string? PropostaId = null)
{
    public string? ObterPropostaId() => PropostaSelecionadaId ?? PropostaId;
}
