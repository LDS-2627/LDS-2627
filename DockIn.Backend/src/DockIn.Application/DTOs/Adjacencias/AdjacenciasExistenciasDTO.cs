using DockIn.Application.DTOs.Existencias;

namespace DockIn.Application.DTOs.Adjacencias;

public record AdjacenciasExistenciasDTO(
    long LocalizacaoOrigemId, long ArmazemId, string CodigoOrigem, bool OrigemAtiva,
    IReadOnlyList<LocalizacaoExistenciasDTO> Adjacentes);
