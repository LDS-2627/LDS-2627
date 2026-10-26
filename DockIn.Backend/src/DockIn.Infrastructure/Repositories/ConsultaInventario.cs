using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Interfaces;
using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public class ConsultaInventario : IConsultaInventario
{
    private readonly ApplicationDbContext _context;

    public ConsultaInventario(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id)
    {
        var localizacao = await _context.Localizacoes
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);

        if (localizacao == null)
        {
            return null;
        }

        return new IdentificacaoConsultaDto(localizacao.Id,
            localizacao.ArmazemId,
            localizacao.Codigo,
            localizacao.Tipo,
            localizacao.Ativo);
    }

    public async Task<IReadOnlyList<ExistenciaResultado>> ObterExistenciasAsync(long localizacaoId, DateOnly hoje)
    {
        return await _context.StocksLocalizacao
            .AsNoTracking()
            .Where(stock => stock.LocalizacaoId == localizacaoId)
            .OrderBy(s => s.Lote.ArtigoId)
            .ThenBy(s => s.LoteId)
            .Select(s => new ExistenciaResultado(
                s.Id,
                s.Lote.ArtigoId,
                s.Lote.Artigo.Nome,
                s.Lote.Artigo.Ativo,
                s.Lote.Id,
                s.Lote.Referencia,
                s.Lote.Validade,
                s.Quantidade,
                s.Lote.Validade.HasValue && s.Lote.Validade < hoje,
                s.Lote.Artigo.Unidade.ToString(),
                s.Versao
            ))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<long>> ObterAdjacentesAsync(long localizacaoId, long armazemId)
    {
        var ligacoes = _context.Ligacoes
            .AsNoTracking()
            .Where(l => l.ArmazemId == armazemId);

        var ligacaoA = ligacoes
            .Where(l => l.LocalizacaoAId == localizacaoId)
            .Select(l => l.LocalizacaoBId);

        var ligacaoB = ligacoes
            .Where(l => l.LocalizacaoBId == localizacaoId)
            .Select(l => l.LocalizacaoAId);

        return await ligacaoA
            .Concat(ligacaoB)
            .OrderBy(id => id)
            .ToListAsync();
    }

    public async Task<PaginaValidades> ConsultarValidadesAsync(PoliticaValidade politica, FiltroInventario filtro)
    {
        IQueryable<StockLocalizacao> query = _context.StocksLocalizacao
            .AsNoTracking()
            .Where(s => s.Lote.Validade.HasValue &&
                        s.Lote.Validade <= politica.DataLimite);
        if (!politica.IncluirExpirados)
        {
            query = query.Where(s => s.Lote.Validade >= politica.DataReferencia);
        }

        if (!politica.IncluirQuantidadeZero)
        {
            query = query.Where(s => s.Quantidade >= 0);
        }

        long total = await query.LongCountAsync();
        var itens = await query
            .OrderBy(s => s.Lote.Validade)
            .ThenBy(s => s.LoteId)
            .Skip((filtro.NumeroPagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .Select(s => new ValidadeResultado(
                s.LoteId,
                s.Lote.ArtigoId,
                s.Lote.Artigo.Nome,
                s.Lote.Referencia,
                s.Lote.Validade!.Value,
                s.Lote.ArmazemId,
                s.LocalizacaoId,
                s.Localizacao.Codigo,
                s.Lote.Artigo.Unidade,
                s.Quantidade,
                s.Lote.Validade >= politica.DataReferencia))
            .ToListAsync();

        return new PaginaValidades(itens,
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            total,
            politica.DataReferencia,
            politica.AntecedenciaDias,
            politica.IncluirExpirados,
            politica.IncluirQuantidadeZero);
    }
}