using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<ITransacaoLicitacao> IniciarAsync();

    Task<Licitacao?> ObterPorIdAsync(long id);
}