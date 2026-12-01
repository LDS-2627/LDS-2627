using System.Globalization;
using DockIn.Application.DTOs;
using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Interfaces;
using DockIn.Application.Mappers;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class LicitacaoRepository : ILicitacaoRepository
{
    private readonly ApplicationDbContext _context;

    public LicitacaoRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Pagina<LicitacaoPublica>> ConsultarAbertasAsync(int numeroPagina, int tamanhoPagina)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(numeroPagina, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(tamanhoPagina, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tamanhoPagina, 100);

        var abertas = _context.Licitacoes.AsNoTracking()
            .Where(l => l.Estado == EstadoLicitacao.Aberto);
        var total = await abertas.LongCountAsync();
        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;

        if (deslocamento >= total)
            return new Pagina<LicitacaoPublica>([], numeroPagina, tamanhoPagina,
                total);

        // Skip aceita int. Subconsultas mantêm os deslocamentos maiores
        // na base de dados, sem conversões inseguras ou somas int no SQL.
        while (deslocamento > int.MaxValue)
        {
            var restantes = abertas.OrderBy(l => l.Id)
                .Skip(int.MaxValue)
                .Select(l => l.Id);
            abertas = abertas.Where(l => restantes.Contains(l.Id));
            deslocamento -= int.MaxValue;
        }

        var pagina = abertas.OrderBy(l => l.Id)
            .Skip((int)deslocamento)
            .Take(tamanhoPagina);

        var resultados = await (from licitacao in pagina
                                join artigo in _context.Artigos.AsNoTracking()
                                    on licitacao.ArtigoId equals artigo.Id
                                orderby licitacao.Id
                                select new { Licitacao = licitacao, artigo.Nome, artigo.Unidade })
            .ToListAsync();

        return new Pagina<LicitacaoPublica>(
            resultados.Select(r => r.Licitacao.ParaPublica(r.Nome, r.Unidade))
                .ToArray(),
            numeroPagina, tamanhoPagina, total);
    }

    // F015–F018: licitações abertas com a vista completa do Gestor de Stock (LicitacaoDTO).
    public async Task<Pagina<LicitacaoDTO>> ConsultarAbertasGestorAsync(int numeroPagina, int tamanhoPagina)
    {
        var abertas = _context.Licitacoes.AsNoTracking()
            .Where(l => l.Estado == EstadoLicitacao.Aberto);

        var total = await abertas.LongCountAsync();

        long deslocamento = ((long)numeroPagina - 1) * tamanhoPagina;
        if (deslocamento >= total)
            return new Pagina<LicitacaoDTO>([], numeroPagina, tamanhoPagina, total);

        var pagina = abertas.OrderBy(l => l.Id)
            .Skip(checked((int)deslocamento))
            .Take(tamanhoPagina);

        var resultados = await (from licitacao in pagina
                                join artigo in _context.Artigos.AsNoTracking()
                                    on licitacao.ArtigoId equals artigo.Id
                                orderby licitacao.Id
                                select new { Licitacao = licitacao, Artigo = artigo })
            .ToListAsync();

        return new Pagina<LicitacaoDTO>(
            resultados.Select(r => r.Licitacao.ParaDTO(r.Artigo)).ToArray(),
            numeroPagina, tamanhoPagina, total);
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

    public async Task<Pagina<LicitacaoPublica>> HistoricoLicitacoes(EstadoLicitacao estadoLicitacao, int pagina = 1,
        int tamanho = 10)
    {
        var queryEstado = _context.Licitacoes
            .AsNoTracking()
            .Where(l => l.Estado == estadoLicitacao);

        var total = await queryEstado.LongCountAsync();
        var (saltar, tirar) = Paginacao.Calcular(pagina, tamanho, total);

        var paginaQuery = queryEstado
            .OrderByDescending(l => l.Id)
            .Skip(saltar)
            .Take(tirar);

        var itens = await paginaQuery.AsNoTracking()
            .Select(t => new
                LicitacaoPublica(t.Id,
                    t.ArtigoId,
                    t.Artigo.Nome,
                    t.Artigo.Unidade,
                    t.QuantidadePretendida,
                    t.PrazoSubmissao,
                    t.Estado)
            )
            .ToListAsync();

        return new Pagina<LicitacaoPublica>(itens,
            pagina,
            tamanho,
            total);
    }

    public async Task<ITransacaoLicitacao> IniciarAsync()
    {
        var transacao = await _context.Database.BeginTransactionAsync();

        return new TransacaoLicitacao(_context, transacao);
    }

    public async Task<Licitacao?> ObterPorIdAsync(long id)
    {
        return await _context.Licitacoes.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);
    }
}