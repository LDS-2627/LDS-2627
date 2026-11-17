namespace DockIn.Application.DTOs.Existencias;

public record ExistenciaAlocadaDTO(
    long LocalizacaoId,
    decimal Quantidade,
    long Versao
);
