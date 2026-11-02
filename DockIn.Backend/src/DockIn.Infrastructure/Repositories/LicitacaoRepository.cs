using DockIn.Application.Interfaces;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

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

    public async Task<Licitacao?> ObterPorIdAsync(long id)
    {
        return await _context.Licitacoes.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
    }
}