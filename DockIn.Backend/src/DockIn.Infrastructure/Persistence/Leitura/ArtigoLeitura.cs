namespace DockIn.Infrastructure.Persistence.Leitura;

public sealed class ArtigoLeitura
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public bool Ativo { get; set; }
    public string UnidadeCodigo { get; set; } = string.Empty;
}
