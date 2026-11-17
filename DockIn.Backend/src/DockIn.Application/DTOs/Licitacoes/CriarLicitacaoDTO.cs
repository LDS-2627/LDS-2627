namespace DockIn.Application.DTOs.Licitacoes;

public sealed record CriarLicitacaoDTO(
    long ArtigoId,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao);
