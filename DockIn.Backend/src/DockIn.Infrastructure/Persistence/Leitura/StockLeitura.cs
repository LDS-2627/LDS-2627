namespace DockIn.Infrastructure.Persistence.Leitura;

public sealed class StockLeitura
{
    public long Id { get; set; }
    public long LocalizacaoId { get; set; }
    public long LoteId { get; set; }
    public decimal Quantidade { get; set; }
    public long Versao { get; set; }
}
