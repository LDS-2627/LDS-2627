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

public sealed record FiltrarHistoricoConsultas(
    int pagina = 1,
    int tamanho = 30);
