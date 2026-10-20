using DockIn.Application.Abstractions;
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

            _context.Licitacoes.Add(licitacao);
            _licitacoesAdicionadas.Add(licitacao);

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
                    foreach (var licitacao in _licitacoesAdicionadas)
                    {
                        _context.Entry(licitacao).State =
                            EntityState.Detached;
                    }
                }
            }
        }
    }
