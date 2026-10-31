using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Domain.Models;

namespace DockIn.Application.Interfaces;

public interface ILicitacaoRepository
{
    Task<PaginaDto<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina);
    Task<LicitacaoPublica?> ObterAbertaAsync(long id);

    Task<ITransacaoLicitacao> IniciarAsync();

    Task<Licitacao?> ObterPorIdAsync(long id);
}
