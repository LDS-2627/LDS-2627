using DockIn.Domain.Models;
namespace DockIn.Infrastructure.Persistence;

public sealed class DadosEmMemoria
{
    internal object Sincronizacao { get; } = new();
    internal List<Localizacao> Localizacoes { get; } = new();
    internal List<LigacaoLocalizacao> Ligacoes { get; } = new();
    internal List<Armazem> Armazens { get; }
    internal long ProximoId { get; set; } = 1;
    public DadosEmMemoria(IEnumerable<(long Id, string Nome, bool Ativo)>? armazens = null)
    {
        var referencias = (armazens ?? []).ToArray();
        if (referencias.Any(a => a.Id <= 0) || referencias.GroupBy(a => a.Id).Any(g => g.Count() > 1))
            throw new ArgumentException("Identificadores de armazém inválidos ou duplicados.");
        Armazens = referencias.Select(a => new Armazem(a.Id, a.Nome, ativo: a.Ativo)).ToList();
    }
}
