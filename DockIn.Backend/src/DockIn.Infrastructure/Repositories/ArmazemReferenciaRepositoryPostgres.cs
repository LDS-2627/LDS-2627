using DockIn.Application.Abstractions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace DockIn.Infrastructure.Repositories;

public sealed class ArmazemReferenciaRepositoryPostgres(LocalizacoesDbContext context) : IArmazemRepository
{
    public Task<Armazem?> ObterArmazemPorId(long id)
        => context.Set<Armazem>().AsNoTracking().SingleOrDefaultAsync(a => a.ArmazemId == id);
    public async Task<IEnumerable<Armazem>?> ObterArmazemPaginado(int pagina, int tamanho = 5)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100 || ((long)pagina - 1) * tamanho > int.MaxValue)
            throw new ArgumentException("Paginação inválida.");
        return await context.Set<Armazem>().AsNoTracking().OrderBy(a => a.ArmazemId)
            .Skip((pagina - 1) * tamanho).Take(tamanho).ToArrayAsync();
    }
    public Task CriarArmazem(Armazem armazem) => throw new NotSupportedException("A gestão de armazéns pertence à I021.");
    public void RemoverArmazem(Armazem armazem) => throw new NotSupportedException("A gestão de armazéns pertence à I021.");
    public Task GuardarAlteracoes() => Task.CompletedTask;
}
