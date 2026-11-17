using DockIn.Application.DTOs;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;

namespace DockIn.Application.Service;

public sealed class ConsultaPropostasService(IConsultaPropostasRepository repository, IAutorizacao autorizacao)
{
    public Task<Pagina<ParticipacaoLicitacaoResultado>> ConsultarParticipacoesAsync(
        int numeroPagina = 1, int tamanhoPagina = 30)
    {
        var licitadorId = autorizacao.ExigirLicitador();
        ValidarPagina(numeroPagina, tamanhoPagina);
        if ((long)(numeroPagina - 1) * tamanhoPagina > int.MaxValue)
            throw new ArgumentException("Os parâmetros de paginação são inválidos.");
        return repository.ObterParticipacoesAsync(licitadorId, numeroPagina, tamanhoPagina);
    }

    public Task<ParticipacaoLicitacaoResultado?> ConsultarParticipacaoAsync(long licitacaoId)
    {
        var licitadorId = autorizacao.ExigirLicitador();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(licitacaoId);
        return repository.ObterParticipacaoPorIdAsync(licitacaoId, licitadorId);
    }

    public async Task<IReadOnlyList<PropostaResultado>> ConsultarMinhasAsync()
    {
        long licitadorId = autorizacao.ExigirLicitador();
        return await repository.ObterDoLicitadorAsync(licitadorId);
    }

    public async Task<PropostaResultado?> ConsultarMinhaAsync(long id)
    {
        long licitadorId = autorizacao.ExigirLicitador();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        return await repository.ObterDoLicitadorPorIdAsync(id, licitadorId);
    }

    public async Task<IReadOnlyList<PropostaResultado>> ConsultarRecebidasAsync(long licitacaoId)
    {
        autorizacao.ExigirGestaoLicitacoes();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(licitacaoId);
        return await repository.ObterRecebidasAsync(licitacaoId);
    }

    public async Task<PaginaPropostas> ConsultarMinhasAsync(int numeroPagina, int tamanhoPagina)
    {
        long licitadorId = autorizacao.ExigirLicitador();
        ValidarPagina(numeroPagina, tamanhoPagina);
        return await repository.ObterPaginaDoLicitadorAsync(licitadorId, numeroPagina, tamanhoPagina);
    }

    public async Task<PaginaPropostas> ConsultarRecebidasAsync(long licitacaoId, int numeroPagina, int tamanhoPagina)
    {
        autorizacao.ExigirGestaoLicitacoes();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(licitacaoId);
        ValidarPagina(numeroPagina, tamanhoPagina);
        return await repository.ObterPaginaRecebidasAsync(licitacaoId, numeroPagina, tamanhoPagina);
    }

    private static void ValidarPagina(int numeroPagina, int tamanhoPagina)
    {
        if (numeroPagina < 1 || tamanhoPagina is < 1 or > 100)
            throw new ArgumentException("Paginação inválida: número >= 1 e tamanho de 1 a 100.");
    }
}
