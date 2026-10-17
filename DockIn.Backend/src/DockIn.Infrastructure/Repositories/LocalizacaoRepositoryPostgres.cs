using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace DockIn.Infrastructure.Repositories;

public sealed class LocalizacaoRepositoryPostgres(LocalizacoesDbContext context) : ILocalizacaoRepository
{
    public Task<Localizacao?> ObterLocalizacao(long armazemId, long id)
        => context.Localizacoes.SingleOrDefaultAsync(l => l.ArmazemId == armazemId && l.LocalizacaoId == id);
    public Task<Localizacao?> ObterPorIdAsync(long id)
        => context.Localizacoes.SingleOrDefaultAsync(l => l.LocalizacaoId == id);
    public async Task<IReadOnlyList<Localizacao>> ObterTodasAsync()
        => await context.Localizacoes.AsNoTracking().OrderBy(l => l.LocalizacaoId).ToArrayAsync();
    public async Task<IEnumerable<Localizacao>> ObterLocalizacaoPaginada(int pagina = 1, int tamanho = 5)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100 || ((long)pagina - 1) * tamanho > int.MaxValue)
            throw new LocalizacaoInvalidaException("Paginação inválida.");
        return await context.Localizacoes.AsNoTracking().OrderBy(l => l.LocalizacaoId)
            .Skip((pagina - 1) * tamanho).Take(tamanho).ToArrayAsync();
    }
    public Task<bool> CodigoExiste(long armazemId, string codigo, long ignorarId = 0)
        => context.Localizacoes.AnyAsync(l => l.ArmazemId == armazemId && l.Codigo == codigo && l.LocalizacaoId != ignorarId);
    public async Task<Localizacao> CriarLocalizacao(Localizacao localizacao)
    {
        ArgumentNullException.ThrowIfNull(localizacao);
        context.Localizacoes.Add(localizacao);
        await GuardarAlteracoes();
        return localizacao;
    }
    public async Task GuardarAlteracoes()
    {
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new ConflitoPersistenciaException("O registo foi alterado ou removido. Volte a consultar."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
        { throw new CodigoLocalizacaoDuplicadoException("O código já existe neste armazém."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        { throw new ConflitoPersistenciaException("O armazém referenciado já não está disponível."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.CheckViolation)
        { throw new LocalizacaoInvalidaException("Os dados da localização violam as restrições definidas."); }
    }
}
