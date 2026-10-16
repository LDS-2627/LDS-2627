using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
namespace DockIn.Infrastructure.Repositories;

// Adaptador de consulta temporário. Substituir pelo contrato comum I021 na integração.
public sealed class ArmazemReferenciaRepository(DadosEmMemoria dados) : IArmazemRepository
{
    public Task<Armazem?> ObterArmazemPorId(long id)
    {
        lock (dados.Sincronizacao) return Task.FromResult(dados.Armazens.SingleOrDefault(a => a.ArmazemId == id));
    }
    public Task<IEnumerable<Armazem>?> ObterArmazemPaginado(int pagina, int tamanho = 5)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100) throw new ArgumentException("Paginação inválida.");
        lock (dados.Sincronizacao) return Task.FromResult<IEnumerable<Armazem>?>(dados.Armazens
            .OrderBy(a => a.ArmazemId).Skip(checked((pagina - 1) * tamanho)).Take(tamanho).ToArray());
    }
    public Task CriarArmazem(Armazem armazem) => throw new NotSupportedException("A gestão de armazéns pertence à I021.");
    public void RemoverArmazem(Armazem armazem) => throw new NotSupportedException("A gestão de armazéns pertence à I021.");
    public Task GuardarAlteracoes() => Task.CompletedTask;
}
