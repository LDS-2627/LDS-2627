using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DockIn.Infrastructure.Repositories;

public sealed class UtilizadorRepository : IUtilizadorRepository
{
    private readonly ApplicationDbContext _context;

    public UtilizadorRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Utilizador?> ObterPorIdAsync(long id)
    {
        return _context.Utilizadores.SingleOrDefaultAsync(utilizador => utilizador.Id == id);
    }

    public Task<Utilizador?> ObterPorEmailAsync(string email)
    {
        return _context.Utilizadores.SingleOrDefaultAsync(utilizador => utilizador.EmailNormalizado == email);
    }

    public Task AdicionarAsync(Utilizador user)
    {
        _context.Utilizadores.Add(user);
        return Task.CompletedTask;
    }

    public Task RemoverAsync(Utilizador user)
    {
        _context.Utilizadores.Remove(user);
        return Task.CompletedTask;
    }

    private IQueryable<Utilizador> Filtrar(string? pesquisa, bool? ativo)
    {
        var query = _context.Utilizadores.AsNoTracking();
        if (ativo.HasValue) query = query.Where(u => u.Ativo == ativo.Value);
        if (!string.IsNullOrWhiteSpace(pesquisa))
        {
            var texto = pesquisa.Trim().ToLowerInvariant();
            query = query.Where(u => u.Nome.ToLower().Contains(texto) || u.EmailNormalizado.Contains(texto));
        }

        return query;
    }

    public async Task<IEnumerable<Utilizador>> ListarPaginadosAsync(int pagina = 1, int tamanho = 30,
        string? pesquisa = null, bool? ativo = null)
    {
        return await Filtrar(pesquisa, ativo).OrderBy(u => u.Id)
            .Skip(checked((pagina - 1) * tamanho)).Take(tamanho).ToListAsync();
    }

    public Task<long> ContarAsync(string? pesquisa = null, bool? ativo = null)
    {
        return Filtrar(pesquisa, ativo).LongCountAsync();
    }

    public Task<long> ContarAdministradoresAtivosAsync()
    {
        return _context.Utilizadores.LongCountAsync(u => u.Perfil == Perfil.Administrador && u.Ativo);
    }

    public async Task GuardarAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            var erroPostgres = exception.InnerException as PostgresException;
            if (erroPostgres != null &&
                erroPostgres.SqlState == PostgresErrorCodes.UniqueViolation &&
                erroPostgres.ConstraintName == "ux_utilizador_email_normalizado")
            {
                throw new ConflitoException("Já existe um utilizador com este email.", exception);
            }

            throw;
        }
    }
}