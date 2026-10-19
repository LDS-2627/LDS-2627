using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
namespace Application.Tests.Apoio;

internal class ArmazemRepositoryFake(Cenario cenario) : IArmazemRepository
{
    public Task<Armazem?> ObterArmazemPorId(long id) => Task.FromResult(cenario.Armazens.SingleOrDefault(a => a.ArmazemId == id));
    public Task<IEnumerable<Armazem>?> ObterArmazemPaginado(int pagina, int tamanho = 5) => Task.FromResult<IEnumerable<Armazem>?>(cenario.Armazens.Skip((pagina - 1) * tamanho).Take(tamanho).ToList());
    public Task CriarArmazem(Armazem a) { cenario.Armazens.Add(a); return Task.CompletedTask; }
    public void RemoverArmazem(Armazem a) => cenario.Armazens.Remove(a);
    public Task GuardarAlteracoes() => Task.CompletedTask;
}
