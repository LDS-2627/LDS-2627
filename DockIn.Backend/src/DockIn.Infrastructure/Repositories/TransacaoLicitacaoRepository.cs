using DockIn.Application.Interfaces;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DockIn.Infrastructure.Repositories;

internal sealed class TransacaoLicitacao : ITransacaoLicitacao
{
    private readonly ApplicationDbContext _context;
    private readonly IDbContextTransaction _transacao;
    private readonly List<Licitacao> _licitacoesAdicionadas = new();
    private readonly List<Proposta> _propostasAdicionadas = new();

    public Task<Licitacao?> ObterLicitacaoComBloqueioAsync(long id)
    {
        // A mesma linha deve ser bloqueada pelo futuro encerramento da licitação.
        // AsNoTracking evita reutilizar um estado anterior ao bloqueio no ChangeTracker.
        return _context.Licitacoes.FromSqlInterpolated(
                $"SELECT * FROM public.licitacao WHERE id = {id} FOR UPDATE")
            .AsNoTracking().SingleOrDefaultAsync();
    }

    public async Task AdicionarPropostaAsync(Proposta proposta)
    {
        ArgumentNullException.ThrowIfNull(proposta);
        _propostasAdicionadas.Add(proposta);
        _context.Set<Proposta>().Add(proposta);
        await _context.SaveChangesAsync();
    }

    public Task<Proposta?> ObterPropostaAsync(long id)
    {
        return _context.Set<Proposta>()
            .FirstOrDefaultAsync(proposta => proposta.Id == id);
    }

    private bool _confirmada;

    public TransacaoLicitacao(
        ApplicationDbContext context,
        IDbContextTransaction transacao)
    {
        _context = context;
        _transacao = transacao;
    }

    public Task<Artigo?> ObterArtigoAsync(long artigoId)
    {
        return _context.Artigos
            .AsNoTracking()
            .FirstOrDefaultAsync(artigo => artigo.Id == artigoId);
    }

    public async Task GuardarAsync(Licitacao licitacao)
    {
        ArgumentNullException.ThrowIfNull(licitacao);

        if (licitacao.Id == 0)
        {
            _context.Licitacoes.Add(licitacao);
            _licitacoesAdicionadas.Add(licitacao);
        }
        else
        {
            var entry = _context.Entry(licitacao);
            if (entry.State == EntityState.Detached)
            {
                _context.Licitacoes.Update(licitacao);
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task ConfirmarAsync()
    {
        await _transacao.CommitAsync();
        _confirmada = true;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _transacao.DisposeAsync();
        }
        finally
        {
            if (!_confirmada)
            {
                foreach (var proposta in _propostasAdicionadas)
                    _context.Entry(proposta).State = EntityState.Detached;
                foreach (var licitacao in _licitacoesAdicionadas)
                {
                    _context.Entry(licitacao).State =
                        EntityState.Detached;
                }
            }
        }
    }
}
