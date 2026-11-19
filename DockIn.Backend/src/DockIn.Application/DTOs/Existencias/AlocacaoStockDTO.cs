namespace DockIn.Application.DTOs.Existencias;

public record AlocacaoStockDTO(
    long LoteId,
    ExistenciaAlocadaDTO Origem,
    ExistenciaAlocadaDTO Destino
);
