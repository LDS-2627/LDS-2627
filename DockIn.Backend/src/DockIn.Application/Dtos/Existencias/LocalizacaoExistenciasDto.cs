namespace DockIn.Application.Dtos.Existencias;

public record LocalizacaoExistenciasDto(
    long LocalizacaoId,
    long ArmazemId,
    string Codigo,
    string Tipo,
    bool Ativa,
    bool TemStock,
    bool TemRegistos,
    IReadOnlyList<ExistenciaDto> Existencias);