using DockIn.Domain.Enums;

namespace DockIn.Application.DTOs;

// O contrato público usa strings para IDs e quantidades, conforme a documentação da API.
public sealed record NovoLoteEntradaDto(
    string ArtigoId,
    string Referencia,
    DateOnly? Validade);

public sealed record RegistarEntradaStockDto(
    string LocalizacaoId,
    string Quantidade,
    string? LoteId = null,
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