namespace DockIn.Domain.Entidades;

public sealed record LoteEntrada(long Id, long ArtigoId, long ArmazemId, string Referencia, DateOnly? Validade);

public sealed record StockEntrada(long Id, long Versao, decimal Quantidade);

public sealed record MovimentoEntrada(
    long Id,
    long StockLocalizacaoId,
    long UtilizadorId,
    string Tipo,
    decimal QuantidadeAnterior,
    decimal QuantidadeNova,
    DateTimeOffset Data);