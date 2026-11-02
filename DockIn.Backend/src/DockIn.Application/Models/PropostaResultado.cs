namespace DockIn.Application.Models;

public sealed record PropostaResultado(
    long Id,
    long LicitacaoId,
    long LicitadorId,
    decimal ValorTotal,
    int PrazoEntregaDias,
    DateTimeOffset DataSubmissao,
    bool Selecionada);

public sealed record SubmeterPropostaPedido(long LicitacaoId, decimal ValorTotal, int PrazoEntregaDias);