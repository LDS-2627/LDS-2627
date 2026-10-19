using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
namespace Application.Tests.Apoio;

internal class LocalizacaoRepositoryFake(Cenario cenario) : ILocalizacaoRepository
{
    public Task<Localizacao?> ObterLocalizacao(long armazemId, long localizacaoId) => Task.FromResult(cenario.Localizacoes.SingleOrDefault(l => l.ArmazemId == armazemId && l.LocalizacaoId == localizacaoId));
    public Task<IEnumerable<Localizacao>> ObterLocalizacaoPaginada(int pagina = 1, int tamanho = 5) => Task.FromResult<IEnumerable<Localizacao>>(cenario.Localizacoes.OrderBy(l => l.LocalizacaoId).Skip((pagina - 1) * tamanho).Take(tamanho).ToList());
    public Task<bool> CodigoExiste(long armazemId, string codigo, long ignorarId = 0) => Task.FromResult(cenario.Localizacoes.Any(l => l.ArmazemId == armazemId && l.Codigo == codigo && l.LocalizacaoId != ignorarId));
    public Task<Localizacao> CriarLocalizacao(Localizacao l)
    {
        var id = cenario.Localizacoes.Count == 0 ? 1 : cenario.Localizacoes.Max(x => x.LocalizacaoId) + 1;
        var criada = new Localizacao(id, l.ArmazemId, l.Codigo, l.Tipo, l.Ativo);
        cenario.Localizacoes.Add(criada);
        return Task.FromResult(criada);
    }
    public Task GuardarAlteracoes() => Task.CompletedTask;
}
