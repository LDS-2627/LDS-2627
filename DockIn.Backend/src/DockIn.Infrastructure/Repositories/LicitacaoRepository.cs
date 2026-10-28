using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace DockIn.Infrastructure.Repositories;

public sealed class LicitacaoRepository : ILicitacaoRepository
{
    public async Task<PaginaDto<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numeroPagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamanhoPagina, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamanhoPagina, 100);

        var total = await _context.Licitacoes.AsNoTracking()
            .LongCountAsync(l => l.Estado == EstadoLicitacao.Aberto);
        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
            return new PaginaDto<LicitacaoPublica>([], numeroPagina, tamanhoPagina,
                total.ToString(CultureInfo.InvariantCulture));

        // PostgreSQL OFFSET aceita bigint, ao contrário de Queryable.Skip(int).
        var pagina = _context.Licitacoes.FromSqlInterpolated($"""
            SELECT * FROM public.licitacao
            WHERE estado = 'Aberto'
            ORDER BY id
            OFFSET {deslocamento} LIMIT {tamanhoPagina}
            """).AsNoTracking();

        var resultados = await (from licitacao in pagina
                                join artigo in _context.Artigos.AsNoTracking()
                                    on licitacao.ArtigoId equals artigo.Id
                                orderby licitacao.Id
                                select new { Licitacao = licitacao, artigo.Nome, artigo.Unidade })
            .ToListAsync();

        return new PaginaDto<LicitacaoPublica>(
            resultados.Select(r => r.Licitacao.ParaPublica(r.Nome, r.Unidade)).ToArray(),
            numeroPagina, tamanhoPagina, total.ToString(CultureInfo.InvariantCulture));
    }

    public async Task<LicitacaoPublica?> ObterAbertaAsync(long id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        var resultado = await (from licitacao in _context.Licitacoes.AsNoTracking()
                               join artigo in _context.Artigos.AsNoTracking()
                                   on licitacao.ArtigoId equals artigo.Id
                               where licitacao.Id == id && licitacao.Estado == EstadoLicitacao.Aberto
                               select new { Licitacao = licitacao, artigo.Nome, artigo.Unidade })
            .SingleOrDefaultAsync();

        return resultado?.Licitacao.ParaPublica(resultado.Nome, resultado.Unidade);
    }

    private readonly ApplicationDbContext _context;

    public LicitacaoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ITransacaoLicitacao> IniciarAsync()
    {
        var transacao = await _context.Database.BeginTransactionAsync();

        return new TransacaoLicitacao(_context, transacao);
    }
}
