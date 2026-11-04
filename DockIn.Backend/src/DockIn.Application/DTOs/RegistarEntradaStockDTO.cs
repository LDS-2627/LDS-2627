using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

public sealed record NovoLoteEntradaDto(
    long ArtigoId,
    string Referencia,
    DateOnly? Validade = null);

public sealed record RegistarEntradaStockDto(
    long LocalizacaoId,
    decimal Quantidade,
    long? LoteId = null,
    NovoLoteEntradaDto? NovoLote = null);

public record RegistarSaidaDto(
    decimal Quantidade,
    long LoteId,
    long LocalizacaoId);

public sealed record MovimentoStockDto(
    long OperacaoStockId,
    long StockLocalizacaoId,
    long UtilizadorId,
    TipoOperacaoStock Tipo,
    decimal QuantidadeResultante,
    string? Justificacao,
    DateTimeOffset Data);