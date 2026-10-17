using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace DockIn.Infrastructure.Repositories;

public sealed class LigacaoRepositoryPostgres(LocalizacoesDbContext context) : ILigacaoRepository
{
    public Task<LigacaoLocalizacao?> ObterLigacao(long a, long b)
    {
        var menor = Math.Min(a, b); var maior = Math.Max(a, b);
        return context.Ligacoes.SingleOrDefaultAsync(l => l.LocalizacaoAId == menor && l.LocalizacaoBId == maior);
    }
    public async Task<IEnumerable<LigacaoLocalizacao>> ObterLigacoes(long armazemId)
    {
        var query = context.Ligacoes.AsNoTracking();
        if (armazemId != 0) query = query.Where(l => l.ArmazemId == armazemId);
        return await query.OrderBy(l => l.LocalizacaoAId).ThenBy(l => l.LocalizacaoBId).ToArrayAsync();
    }
    public async Task CriarLigacao(LigacaoLocalizacao ligacao)
    {
        ArgumentNullException.ThrowIfNull(ligacao);
        context.Ligacoes.Add(ligacao);
        await GuardarAsync();
    }
    public async Task RemoverLigacao(LigacaoLocalizacao ligacao)
    {
        ArgumentNullException.ThrowIfNull(ligacao);
        context.Ligacoes.Remove(ligacao);
        await GuardarAsync();
    }
    private async Task GuardarAsync()
    {
        try { await context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new ConflitoPersistenciaException("A ligação já foi alterada ou removida."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.UniqueViolation)
        { throw new LigacaoDuplicadaException("A ligação já existe."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        { throw new ConflitoPersistenciaException("Os extremos da ligação já não estão disponíveis no mesmo armazém."); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState == PostgresErrorCodes.CheckViolation)
        { throw new LigacaoInvalidaException("A ligação deve respeitar o par canónico A < B."); }
    }
}
