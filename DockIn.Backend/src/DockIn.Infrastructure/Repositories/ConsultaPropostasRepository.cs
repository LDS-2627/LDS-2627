using DockIn.Application.Dtos;
using DockIn.Application.Interfaces;
using DockIn.Application.Models;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaPropostasRepository(ApplicationDbContext context) : IConsultaPropostasRepository
{
    public async Task<Pagina<ParticipacaoLicitacaoResultado>> ObterParticipacoesAsync(
        long licitadorId, int numeroPagina, int tamanhoPagina)
    {
        var query = ParticipacoesDoLicitador(licitadorId);
        var total = await query.LongCountAsync();
        var itens = await ProjetarParticipacoes(query.OrderByDescending(l => l.Id)
                .Skip(checked((numeroPagina - 1) * tamanhoPagina)).Take(tamanhoPagina), licitadorId)
            .ToArrayAsync();
        return new Pagina<ParticipacaoLicitacaoResultado>(itens, numeroPagina, tamanhoPagina, total);
    }

    public Task<ParticipacaoLicitacaoResultado?> ObterParticipacaoPorIdAsync(long licitacaoId, long licitadorId) =>
        ProjetarParticipacoes(ParticipacoesDoLicitador(licitadorId).Where(l => l.Id == licitacaoId), licitadorId)
            .SingleOrDefaultAsync();

    private IQueryable<Licitacao> ParticipacoesDoLicitador(long licitadorId) =>
        context.Licitacoes.AsNoTracking()
            .Where(l => l.Estado == EstadoLicitacao.Encerrado &&
                        context.Propostas.Any(p => p.LicitacaoId == l.Id && p.LicitadorId == licitadorId));

    private IQueryable<ParticipacaoLicitacaoResultado> ProjetarParticipacoes(
        IQueryable<Licitacao> query, long licitadorId) => query
        .Select(l => new ParticipacaoLicitacaoResultado(l.Id, l.ArtigoId, l.Artigo.Nome, l.Artigo.Unidade,
            l.QuantidadePretendida, l.PrazoSubmissao, l.Estado, l.DataEncerramento,
            context.Propostas.Any(p => p.LicitacaoId == l.Id && p.LicitadorId == licitadorId &&
                                      p.Id == l.PropostaSelecionadaId)));

    private IQueryable<Proposta> Propostas => context.Set<Proposta>()
        .AsNoTracking();

    private IQueryable<PropostaResultado> Projetar(IQueryable<Proposta> query) => query
        .OrderByDescending(p => p.DataSubmissao)
        .ThenByDescending(p => p.Id)
        .Select(p => new PropostaResultado(p.Id, p.LicitacaoId, p.LicitadorId, p.ValorTotal,
            p.PrazoEntregaDias, p.DataSubmissao,
            context.Licitacoes.Any(l => l.Id == p.LicitacaoId && l.PropostaSelecionadaId == p.Id)));

    public async Task<IReadOnlyList<PropostaResultado>> ObterDoLicitadorAsync(long licitadorId) =>
        await Projetar(Propostas.Where(p => p.LicitadorId == licitadorId))
            .ToListAsync();

    public Task<PropostaResultado?> ObterDoLicitadorPorIdAsync(long id, long licitadorId) =>
        Projetar(Propostas.Where(p => p.Id == id && p.LicitadorId == licitadorId))
            .SingleOrDefaultAsync();

    public async Task<IReadOnlyList<PropostaResultado>> ObterRecebidasAsync(long licitacaoId)
    {
        await ExigirLicitacaoAsync(licitacaoId);
        return await Projetar(Propostas.Where(p => p.LicitacaoId == licitacaoId))
            .ToListAsync();
    }

    public Task<PaginaPropostas> ObterPaginaDoLicitadorAsync(long licitadorId, int numeroPagina, int tamanhoPagina) =>
        PaginarAsync(Propostas.Where(p => p.LicitadorId == licitadorId), numeroPagina, tamanhoPagina);

    public async Task<PaginaPropostas> ObterPaginaRecebidasAsync(long licitacaoId, int numeroPagina, int tamanhoPagina)
    {
        await ExigirLicitacaoAsync(licitacaoId);
        return await PaginarAsync(Propostas.Where(p => p.LicitacaoId == licitacaoId), numeroPagina, tamanhoPagina);
    }

    private async Task ExigirLicitacaoAsync(long id)
    {
        if (!await context.Licitacoes.AsNoTracking()
                .AnyAsync(l => l.Id == id))
            throw new DockIn.Application.Exceptions.NotFoundException("A licitação não existe.");
    }

    private async Task<PaginaPropostas> PaginarAsync(IQueryable<Proposta> query, int numeroPagina,
        int tamanhoPagina)
    {
        var total = await query.LongCountAsync();
        var offset = ((long)numeroPagina - 1) * tamanhoPagina;
        if (offset >= total)
            return new PaginaPropostas([], numeroPagina, tamanhoPagina, total);

        // Skip aceita int. Subconsultas preservam deslocamentos maiores sem
        // somar offsets int no SQL nem materializar resultados intermédios.
        while (offset > int.MaxValue)
        {
            var restantes = query.OrderByDescending(p => p.DataSubmissao)
                .ThenByDescending(p => p.Id)
                .Skip(int.MaxValue)
                .Select(p => p.Id);
            query = query.Where(p => restantes.Contains(p.Id));
            offset -= int.MaxValue;
        }

        var itens = await Projetar(query)
            .Skip((int)offset)
            .Take(tamanhoPagina)
            .ToListAsync();
        return new PaginaPropostas(itens, numeroPagina, tamanhoPagina, total);
    }
}
