using DockIn.Application.Abstractions;
using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DockIn.Infrastructure.Repositories;

public sealed class LocalizacaoRepository(ApplicationDbContext context) : ILocalizacaoRepository
{
    public Task<Localizacao?> ObterPorIdAsync(long id)
    {
        return context.Localizacoes.SingleOrDefaultAsync(localizacao => localizacao.Id == id);
    }

    public async Task<(IReadOnlyList<Localizacao> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        long? armazemId,
        bool? ativa)
    {
        var query = context.Localizacoes.AsNoTracking();

        if (armazemId.HasValue)
        {
            query = query.Where(localizacao => localizacao.ArmazemId == armazemId.Value);
        }

        if (ativa.HasValue)
        {
            query = query.Where(localizacao => localizacao.Ativo == ativa.Value);
        }

        var total = await query.LongCountAsync();
        var deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
        {
            return ([], total);
        }

        var itens = await query
            .OrderBy(localizacao => localizacao.Id)
            .Skip(checked((int)deslocamento))
            .Take(tamanhoPagina)
            .ToArrayAsync();

        return (itens, total);
    }

    public Task<bool> CodigoExisteAsync(long armazemId, string codigo, long? excluirId = null)
    {
        return context.Localizacoes.AnyAsync(localizacao =>
            localizacao.ArmazemId == armazemId &&
            localizacao.Codigo == codigo &&
            (!excluirId.HasValue || localizacao.Id != excluirId.Value));
    }

    public async Task AdicionarAsync(Localizacao localizacao)
    {
        context.Localizacoes.Add(localizacao);
        await GuardarAsync();
    }

    public async Task AtualizarAsync(Localizacao localizacao)
    {
        context.Localizacoes.Update(localizacao);
        await GuardarAsync();
    }

    private async Task GuardarAsync()
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new CodigoLocalizacaoDuplicadoException("O código já existe neste armazém.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ConflitoException("O armazém referenciado já não está disponível.", ex);
        }
    }
}
