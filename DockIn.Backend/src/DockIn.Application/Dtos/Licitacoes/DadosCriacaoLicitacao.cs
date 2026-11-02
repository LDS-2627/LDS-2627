namespace DockIn.Application.Dtos.Licitacoes;

public sealed record DadosCriacaoLicitacao(
    long ArtigoId,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao);