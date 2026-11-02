using DockIn.Domain.Enums;

namespace DockIn.Application.Dtos.Licitacoes;

public sealed record LicitacaoPublica(
    long Id,
    long ArtigoId,
    string NomeArtigo,
    UnidadeMedida Unidade,
    decimal QuantidadePretendida,
    DateTimeOffset PrazoSubmissao,
    EstadoLicitacao Estado);
