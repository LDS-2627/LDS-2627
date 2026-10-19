namespace DockIn.Infrastructure.Persistence.Leitura;

public sealed class LocalizacaoLeitura
{
    public long Id { get; set; }
    public long ArmazemId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public bool Ativa { get; set; }
}
