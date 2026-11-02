using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ITransacaoLicitacao : IAsyncDisposable
{
    Task<Artigo?> ObterArtigoAsync(long artigoId);

    Task GuardarAsync(Licitacao licitacao);

    Task ConfirmarAsync();
}