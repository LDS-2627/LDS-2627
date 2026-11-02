using DockIn.Domain.Enums;

namespace DockIn.Domain.Models;

public sealed class OperacaoStock
{
    public long Id { get; private set; }

    public long StockLocalizacaoId { get; private set; }

    public long UtilizadorId { get; private set; }

    public TipoOperacaoStock Tipo { get; private set; }

    public decimal QuantidadeResultante { get; private set; }

    public string? Justificacao { get; private set; }

    public DateTimeOffset Data { get; private set; }

    public StockLocalizacao StockLocalizacao { get; private set; } = null!;

    private OperacaoStock()
    {
    }

    public static OperacaoStock Criar(StockLocalizacao stock,
        long utilizadorId,
        TipoOperacaoStock tipo,
        decimal quantidadeResultante,
        string? justificacao,
        DateTimeOffset data)
    {
        if (tipo == TipoOperacaoStock.Ajuste && string.IsNullOrWhiteSpace(justificacao))
        {
            throw new ArgumentException("A justificação é obrigatória no ajuste.", nameof(justificacao));
        }

        return new OperacaoStock
        {
            StockLocalizacaoId = stock.Id,
            StockLocalizacao = stock,
            UtilizadorId = utilizadorId,
            Tipo = tipo,
            QuantidadeResultante = quantidadeResultante,
            Justificacao = justificacao?.Trim(),
            Data = data
        };
    }
}