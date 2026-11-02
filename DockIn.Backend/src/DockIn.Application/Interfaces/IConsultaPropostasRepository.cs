using DockIn.Application.Models;

namespace DockIn.Application.Interfaces;

public interface IConsultaPropostasRepository
{
    Task<IReadOnlyList<PropostaResultado>> ObterDoLicitadorAsync(long licitadorId);
    Task<PropostaResultado?> ObterDoLicitadorPorIdAsync(long id, long licitadorId);
    Task<IReadOnlyList<PropostaResultado>> ObterRecebidasAsync(long licitacaoId);
    Task<PaginaPropostas> ObterPaginaDoLicitadorAsync(long licitadorId, int numeroPagina, int tamanhoPagina);
    Task<PaginaPropostas> ObterPaginaRecebidasAsync(long licitacaoId, int numeroPagina, int tamanhoPagina);
}