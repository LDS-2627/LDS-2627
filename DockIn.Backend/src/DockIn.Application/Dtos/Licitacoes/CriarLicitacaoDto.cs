namespace DockIn.Application.Dtos.Licitacoes;

public sealed record CriarLicitacaoDto(
    string? ArtigoId,
    string? QuantidadePretendida,
    string? PrazoSubmissao);