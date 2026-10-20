namespace DockIn.Domain.Models;

public class Lote
{
    public long Id { get; private set; }

    public long ArtigoId { get; private set; }

    public string Referencia { get; private set; } = string.Empty;

    public DateOnly? Validade { get; private set; }

    private Lote()
    {
    }
}
