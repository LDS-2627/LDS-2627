namespace DockIn.Api.Contratos.Licitacoes;

public sealed record CriarLicitacaoRequest(
    long ArtigoId,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao);
