using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ITransacaoLicitacao : IAsyncDisposable
{
    Task<Licitacao?> ObterLicitacaoComBloqueioAsync(long id);
    Task AdicionarPropostaAsync(Proposta proposta);
    Task<Proposta?> ObterPropostaAsync(long id);

    Task<Artigo?> ObterArtigoAsync(long artigoId);

    Task GuardarAsync(Licitacao licitacao);

    Task ConfirmarAsync();
}