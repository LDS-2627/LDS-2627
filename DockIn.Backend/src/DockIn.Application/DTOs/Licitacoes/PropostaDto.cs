namespace DockIn.Application.Dtos.Licitacoes;

public sealed record PropostaDto(
    string Id,
    string LicitacaoId,
    string LicitadorId,
    string ValorTotal,
    int PrazoEntregaDias,
    string DataSubmissao,
    bool Selecionada);