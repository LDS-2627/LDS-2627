namespace DockIn.Infrastructure.Persistence.Leitura;

public sealed class LoteLeitura
{
    public long Id { get; set; }
    public long ArtigoId { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public DateOnly? Validade { get; set; }
}
