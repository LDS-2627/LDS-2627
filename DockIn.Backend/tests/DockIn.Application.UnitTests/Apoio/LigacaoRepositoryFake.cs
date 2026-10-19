using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
namespace Application.Tests.Apoio;

internal class LigacaoRepositoryFake(Cenario cenario) : ILigacaoRepository
{
    public Task<LigacaoLocalizacao?> ObterLigacao(long a, long b) => Task.FromResult(cenario.Ligacoes.SingleOrDefault(l => l.LocalizacaoAId == Math.Min(a, b) && l.LocalizacaoBId == Math.Max(a, b)));
    public Task<IEnumerable<LigacaoLocalizacao>> ObterLigacoes(long armazemId) => Task.FromResult<IEnumerable<LigacaoLocalizacao>>(cenario.Ligacoes.Where(l => armazemId == 0 || l.ArmazemId == armazemId).ToList());
    public Task CriarLigacao(LigacaoLocalizacao l) { cenario.Ligacoes.Add(l); return Task.CompletedTask; }
    public Task RemoverLigacao(LigacaoLocalizacao l) { cenario.Ligacoes.Remove(l); return Task.CompletedTask; }
}
