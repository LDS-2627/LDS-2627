using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Models;

using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<ITransacaoLicitacao> IniciarAsync();

    Task<Licitacao?> ObterPorIdAsync(long id);
}