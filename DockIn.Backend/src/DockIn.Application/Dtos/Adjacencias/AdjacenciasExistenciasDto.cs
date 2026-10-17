using DockIn.Application.Dtos.Existencias;

namespace DockIn.Application.Dtos.Adjacencias;

public record AdjacenciasExistenciasDto(
    long LocalizacaoOrigemId, long ArmazemId, string CodigoOrigem, bool OrigemAtiva,
    IReadOnlyList<LocalizacaoExistenciasDto> Adjacentes);
