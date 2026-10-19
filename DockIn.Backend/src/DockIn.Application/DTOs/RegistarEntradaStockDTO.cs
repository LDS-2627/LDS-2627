namespace DockIn.Application.DTOs;

// O contrato público usa strings para IDs e quantidades, conforme a documentação da API.
public sealed record NovoLoteEntradaDTO(string ArtigoId, string Referencia, DateOnly? Validade);
public sealed record RegistarEntradaStockDTO(string LocalizacaoId, string Quantidade,
    string? LoteId = null, NovoLoteEntradaDTO? NovoLote = null);
public sealed record MovimentoStockDTO(string Id, string StockLocalizacaoId, string UtilizadorId,
    string Tipo, string QuantidadeAnterior, string QuantidadeNova, string? Justificacao, string Data);
