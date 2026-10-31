using DockIn.Application.Interfaces;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;

namespace DockIn.Infrastructure.Repositories;

public sealed class LicitacaoRepository : ILicitacaoRepository
{
    private readonly ApplicationDbContext _context;

    public LicitacaoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ITransacaoLicitacao> IniciarAsync()
    {
        var transacao = await _context.Database.BeginTransactionAsync();

        return new TransacaoLicitacao(_context, transacao);
    }

    public Task<Licitacao?> ObterPorIdAsync(long id)
    {
        throw new NotImplementedException("Falta escrever a consulta da licitação por identificador.");
    }
}