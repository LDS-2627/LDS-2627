using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina);
    Task<LicitacaoPublica?> ObterAbertaAsync(long id);

    Task<Pagina<LicitacaoPublica>> HistoricoLicitacoes(EstadoLicitacao estadoLicitacao, int pagina = 1,
        int tamanho = 10);

    Task<ITransacaoLicitacao> IniciarAsync();

    Task<Licitacao?> ObterPorIdAsync(long id);
}
