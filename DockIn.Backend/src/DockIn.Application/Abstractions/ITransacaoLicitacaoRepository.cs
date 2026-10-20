namespace DockIn.Application.Abstractions;

using DockIn.Domain.Models;
public interface ITransacaoLicitacao : IAsyncDisposable
{
    Task<Artigo?> ObterArtigoAsync(long artigoId);

    Task GuardarAsync(Licitacao licitacao);

    Task ConfirmarAsync();
}