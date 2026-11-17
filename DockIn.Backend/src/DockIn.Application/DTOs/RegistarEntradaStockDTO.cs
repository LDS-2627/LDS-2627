namespace DockIn.Application.DTOs;

public sealed record RegistarEntradaStockDTO(
    long LocalizacaoId,
    decimal Quantidade,
    long? LoteId = null,
    NovoLoteEntradaDTO? NovoLote = null);
