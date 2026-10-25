namespace DockIn.Application.DTOs;

public record AlocarStockDto(
    long LoteId,
    long LocalizacaoOrigemId,
    long LocalizacaoDestinoId,
    decimal Quantidade);

public record ExistenciaAlocadaDto(
    long LocalizacaoId,
    decimal Quantidade,
    long Versao
);

public record AlocacaoStockDto(
    long LoteId,
    ExistenciaAlocadaDto Origem,
    ExistenciaAlocadaDto Destino
);