using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Licitacoes;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class LicitacaoRepository : ILicitacaoRepository
{
    public async Task<PaginaDto<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numeroPagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamanhoPagina, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamanhoPagina, 100);

        var abertas = _context.Licitacoes.AsNoTracking()
            .Where(l => l.Estado == EstadoLicitacao.Aberto);
        var total = await abertas.LongCountAsync();
        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
            return new PaginaDto<LicitacaoPublica>([], numeroPagina, tamanhoPagina,
                total.ToString(CultureInfo.InvariantCulture));

        // Skip aceita int. Subconsultas mantêm os deslocamentos maiores
        // na base de dados, sem conversões inseguras ou somas int no SQL.
        while (deslocamento > int.MaxValue)
        {
            var restantes = abertas.OrderBy(l => l.Id).Skip(int.MaxValue).Select(l => l.Id);
            abertas = abertas.Where(l => restantes.Contains(l.Id));
            deslocamento -= int.MaxValue;
        }

        var pagina = abertas.OrderBy(l => l.Id).Skip((int)deslocamento).Take(tamanhoPagina);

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

    public Task<Licitacao?> ObterPorIdAsync(long id)
    {
        throw new NotImplementedException("Falta escrever a consulta da licitação por identificador.");
    }
}
