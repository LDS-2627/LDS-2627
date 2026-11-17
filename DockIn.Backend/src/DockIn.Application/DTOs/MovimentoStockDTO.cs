using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public sealed record MovimentoStockDTO(
    long OperacaoStockId,
    long StockLocalizacaoId,
    long UtilizadorId,
    TipoOperacaoStock Tipo,
    decimal QuantidadeResultante,
    string? Justificacao,
    DateTimeOffset Data);
