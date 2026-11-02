using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;

namespace DockIn.Application.Service;

public sealed class ConsultaPropostas(IConsultaPropostasRepository repository, IAutorizacao autorizacao)
{
    public async Task<IReadOnlyList<PropostaResultado>> ConsultarMinhasAsync(IdentidadeUtilizador identidade)
    {
        await autorizacao.ExigirConsultaPropostasPropriasAsync(identidade);
        return await repository.ObterDoLicitadorAsync(identidade.UtilizadorId);
    }

    public async Task<PropostaResultado?> ConsultarMinhaAsync(long id, IdentidadeUtilizador identidade)
    {
        await autorizacao.ExigirConsultaPropostasPropriasAsync(identidade);
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        return await repository.ObterDoLicitadorPorIdAsync(id, identidade.UtilizadorId);
    }

    public async Task<IReadOnlyList<PropostaResultado>> ConsultarRecebidasAsync(long licitacaoId,
        IdentidadeUtilizador identidade)
    {
        await autorizacao.ExigirConsultaPropostasRecebidasAsync(identidade, licitacaoId);
        return await repository.ObterRecebidasAsync(licitacaoId);
    }

    public async Task<PaginaPropostas> ConsultarMinhasAsync(IdentidadeUtilizador identidade, int numeroPagina,
        int tamanhoPagina)
    {
        await autorizacao.ExigirConsultaPropostasPropriasAsync(identidade);
        ValidarPagina(numeroPagina, tamanhoPagina);
        return await repository.ObterPaginaDoLicitadorAsync(identidade.UtilizadorId, numeroPagina, tamanhoPagina);
    }

    public async Task<PaginaPropostas> ConsultarRecebidasAsync(long licitacaoId, IdentidadeUtilizador identidade,
        int numeroPagina, int tamanhoPagina)
    {
        await autorizacao.ExigirConsultaPropostasRecebidasAsync(identidade, licitacaoId);
        ValidarPagina(numeroPagina, tamanhoPagina);
        return await repository.ObterPaginaRecebidasAsync(licitacaoId, numeroPagina, tamanhoPagina);
    }

    private static void ValidarPagina(int numeroPagina, int tamanhoPagina)
    {
        if (numeroPagina < 1 || tamanhoPagina is < 1 or > 100)
            throw new ArgumentException("Paginação inválida: número >= 1 e tamanho de 1 a 100.");
    }
}