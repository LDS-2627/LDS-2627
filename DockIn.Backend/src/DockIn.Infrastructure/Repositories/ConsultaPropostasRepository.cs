using DockIn.Application.Interfaces;
using DockIn.Application.Models;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaPropostasRepository(ApplicationDbContext context) : IConsultaPropostasRepository
{
    private IQueryable<Proposta> Propostas => context.Set<Proposta>().AsNoTracking();

    private IQueryable<PropostaResultado> Projetar(IQueryable<Proposta> query) => query
        .OrderByDescending(p => p.DataSubmissao).ThenByDescending(p => p.Id)
        .Select(p => new PropostaResultado(p.Id, p.LicitacaoId, p.LicitadorId, p.ValorTotal,
            p.PrazoEntregaDias, p.DataSubmissao,
            context.Licitacoes.Any(l => l.Id == p.LicitacaoId && l.PropostaSelecionadaId == p.Id)));

    public async Task<IReadOnlyList<PropostaResultado>> ObterDoLicitadorAsync(long licitadorId) =>
        await Projetar(Propostas.Where(p => p.LicitadorId == licitadorId)).ToListAsync();

    public Task<PropostaResultado?> ObterDoLicitadorPorIdAsync(long id, long licitadorId) =>
        Projetar(Propostas.Where(p => p.Id == id && p.LicitadorId == licitadorId)).SingleOrDefaultAsync();

    public async Task<IReadOnlyList<PropostaResultado>> ObterRecebidasAsync(long licitacaoId)
    {
        await ExigirLicitacaoAsync(licitacaoId);
        return await Projetar(Propostas.Where(p => p.LicitacaoId == licitacaoId)).ToListAsync();
    }

    public Task<PaginaPropostas> ObterPaginaDoLicitadorAsync(long licitadorId, int numeroPagina, int tamanhoPagina) =>
        PaginarAsync(Propostas.Where(p => p.LicitadorId == licitadorId), numeroPagina, tamanhoPagina,
            offset => context.Propostas
                .FromSqlInterpolated(
                    $"SELECT * FROM public.proposta WHERE licitador_id = {licitadorId} ORDER BY data_submissao DESC, id DESC LIMIT {tamanhoPagina} OFFSET {offset}")
                .AsNoTracking());

    public async Task<PaginaPropostas> ObterPaginaRecebidasAsync(long licitacaoId, int numeroPagina, int tamanhoPagina)
    {
        await ExigirLicitacaoAsync(licitacaoId);
        return await PaginarAsync(Propostas.Where(p => p.LicitacaoId == licitacaoId), numeroPagina, tamanhoPagina,
            offset => context.Propostas
                .FromSqlInterpolated(
                    $"SELECT * FROM public.proposta WHERE licitacao_id = {licitacaoId} ORDER BY data_submissao DESC, id DESC LIMIT {tamanhoPagina} OFFSET {offset}")
                .AsNoTracking());
    }

    private async Task ExigirLicitacaoAsync(long id)
    {
        if (!await context.Licitacoes.AsNoTracking().AnyAsync(l => l.Id == id))
            throw new DockIn.Application.Exceptions.NotFoundException("A licitação não existe.");
    }

    private async Task<PaginaPropostas> PaginarAsync(IQueryable<Proposta> query, int numeroPagina,
        int tamanhoPagina,
        Func<long, IQueryable<Proposta>> obterPagina)
    {
        var total = await query.LongCountAsync();
        // OFFSET bigint preserva o contrato mesmo para páginas que ultrapassam Skip(int).
        var offset = (long)(numeroPagina - 1) * tamanhoPagina;
        var itens = await Projetar(obterPagina(offset)).ToListAsync();
        return new PaginaPropostas(itens, numeroPagina, tamanhoPagina, total);
    }
}