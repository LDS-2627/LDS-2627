using DockIn.Domain.Models;
namespace DockIn.Application.Abstractions;

public interface ILocalizacaoRepository
{
    Task<Localizacao?> ObterLocalizacao(long armazemId, long localizacaoId);
    Task<IEnumerable<Localizacao>> ObterLocalizacaoPaginada(int pagina = 1, int tamanho = 5);
    Task<bool> CodigoExiste(long armazemId, string codigo, long ignorarId = 0);
    Task<Localizacao> CriarLocalizacao(Localizacao localizacao);
    Task GuardarAlteracoes();

    async Task<IReadOnlyList<Localizacao>> ObterTodasAsync()
    {
        var resultado = new List<Localizacao>();
        for (var pagina = 1; ; pagina++)
        {
            var lote = (await ObterLocalizacaoPaginada(pagina, 100)).ToArray();
            resultado.AddRange(lote);
            if (lote.Length < 100) return resultado;
        }
    }
    async Task<Localizacao?> ObterPorIdAsync(long id)
        => (await ObterTodasAsync()).SingleOrDefault(l => l.LocalizacaoId == id);
}
