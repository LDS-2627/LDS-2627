using DockIn.Application.Abstractions;
using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DockIn.Infrastructure.Repositories;

public sealed class LigacaoRepository(ApplicationDbContext context) : ILigacaoRepository
{
    public Task<LigacaoLocalizacao?> ObterAsync(long localizacaoAId, long localizacaoBId)
    {
        return context.Ligacoes.SingleOrDefaultAsync(ligacao =>
            ligacao.LocalizacaoAId == localizacaoAId && ligacao.LocalizacaoBId == localizacaoBId);
    }

    public async Task<(IReadOnlyList<LigacaoLocalizacao> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        long? armazemId)
    {
        var query = context.Ligacoes.AsNoTracking();

        if (armazemId.HasValue)
        {
            query = query.Where(ligacao => ligacao.ArmazemId == armazemId.Value);
        }

        var total = await query.LongCountAsync();
        var deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
        {
            return ([], total);
        }

        var itens = await query
            .OrderBy(ligacao => ligacao.LocalizacaoAId)
            .ThenBy(ligacao => ligacao.LocalizacaoBId)
            .Skip(checked((int)deslocamento))
            .Take(tamanhoPagina)
            .ToArrayAsync();

        return (itens, total);
    }

    public async Task AdicionarAsync(LigacaoLocalizacao ligacao)
    {
        context.Ligacoes.Add(ligacao);

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres)
        {
            context.Entry(ligacao).State = EntityState.Detached;

            throw postgres.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => new LigacaoDuplicadaException("A ligação já existe."),
                PostgresErrorCodes.ForeignKeyViolation => new ConflitoException(
                    "Os extremos da ligação já não estão disponíveis no mesmo armazém.", ex),
                _ => ex
            };
        }
    }

    public async Task RemoverAsync(LigacaoLocalizacao ligacao)
    {
        context.Ligacoes.Remove(ligacao);
        await context.SaveChangesAsync();
    }
}
