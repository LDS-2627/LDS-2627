using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina);
    Task<LicitacaoPublica?> ObterAbertaAsync(long id);

    // F015–F018: vista completa das licitações abertas para o Gestor de Stock, ordenada pelo ID.
    Task<Pagina<LicitacaoDTO>> ConsultarAbertasGestorAsync(int numeroPagina, int tamanhoPagina);

    Task<Pagina<LicitacaoPublica>> HistoricoLicitacoes(EstadoLicitacao estadoLicitacao, int pagina = 1,
        int tamanho = 10);

    Task<ITransacaoLicitacao> IniciarAsync();

    Task<Licitacao?> ObterPorIdAsync(long id);
}
