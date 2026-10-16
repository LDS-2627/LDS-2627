using DockIn.Domain.Entities;
namespace DockIn.Infrastructure.Persistence;

public class DadosEmMemoria
{
    internal object Sincronizacao { get; } = new();
    internal List<Localizacao> Localizacoes { get; } = new();
    internal List<LigacaoLocalizacao> Ligacoes { get; } = new();
    internal long ProximoId { get; set; } = 1;
}
