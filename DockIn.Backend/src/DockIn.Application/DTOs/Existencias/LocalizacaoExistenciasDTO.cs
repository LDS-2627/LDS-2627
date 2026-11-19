using DockIn.Application.Models;

namespace DockIn.Application.DTOs.Existencias;

public record LocalizacaoExistenciasDTO(
    long LocalizacaoId,
    long ArmazemId,
    string Codigo,
    string Tipo,
    bool Ativa,
    bool TemStock,
    bool TemRegistos,
    IReadOnlyList<ExistenciaResultado> Existencias);