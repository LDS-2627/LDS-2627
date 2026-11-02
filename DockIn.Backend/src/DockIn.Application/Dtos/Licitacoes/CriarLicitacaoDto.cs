namespace DockIn.Application.Dtos.Licitacoes;

public sealed record CriarLicitacaoDto(
    long ArtigoId,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao);
