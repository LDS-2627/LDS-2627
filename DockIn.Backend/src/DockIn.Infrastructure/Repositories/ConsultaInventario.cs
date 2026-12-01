using DockIn.Application.DTOs.Existencias;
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

    public async Task<IdentificacaoConsultaDTO?> ObterLocalizacaoAsync(long id)
    {
        var localizacao = await _context.Localizacoes
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id);

        if (localizacao == null)
        {
            return null;
        }

        return new IdentificacaoConsultaDTO(localizacao.Id,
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
            query = query.Where(s => s.Quantidade > 0);
        }

        if (filtro.ArtigoId.HasValue)
        {
            query = query.Where(s => s.Lote.ArtigoId == filtro.ArtigoId.Value);
        }

        if (filtro.LoteId.HasValue)
        {
            query = query.Where(s => s.LoteId == filtro.LoteId.Value);
        }

        if (filtro.ArmazemId.HasValue)
        {
            query = query.Where(s => s.Localizacao.ArmazemId == filtro.ArmazemId.Value);
        }

        if (filtro.LocalizacaoId.HasValue)
        {
            query = query.Where(s => s.LocalizacaoId == filtro.LocalizacaoId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var pesquisa = filtro.Pesquisa.Trim().ToLowerInvariant();
            query = query.Where(s =>
                s.Lote.Artigo.Nome.ToLower().Contains(pesquisa) ||
                s.Lote.Referencia.ToLower().Contains(pesquisa) ||
                s.Localizacao.Codigo.ToLower().Contains(pesquisa));
        }

        long total = await query.LongCountAsync();
        var (saltar, tirar) = Paginacao.Calcular(filtro.NumeroPagina, filtro.TamanhoPagina, total);
        var itens = await query
            .OrderBy(s => s.Lote.Validade)
            .ThenBy(s => s.LoteId)
            .ThenBy(s => s.Id)
            .Skip(saltar)
            .Take(tirar)
            .Select(s => new ValidadeResultado(
                s.LoteId,
                s.Lote.ArtigoId,
                s.Lote.Artigo.Nome,
                s.Lote.Referencia,
                s.Lote.Validade!.Value,
                s.Localizacao.ArmazemId,
                s.LocalizacaoId,
                s.Localizacao.Codigo,
                s.Lote.Artigo.Unidade,
                s.Quantidade,
                s.Lote.Validade.Value < politica.DataReferencia))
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

    public async Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarAsync(FiltroInventario filtro)
    {
        var query =
            from stock in _context.StocksLocalizacao.AsNoTracking()
            join lote in _context.Lotes on stock.LoteId equals lote.Id
            join artigo in _context.Artigos on lote.ArtigoId equals artigo.Id
            join local in _context.Localizacoes on stock.LocalizacaoId equals local.Id
            select new
            {
                StockLocalizacaoId = stock.Id,
                local.ArmazemId,
                LocalizacaoId = local.Id,
                CodigoLocalizacao = local.Codigo,
                LocalizacaoAtiva = local.Ativo,
                ArtigoId = artigo.Id,
                NomeArtigo = artigo.Nome,
                LoteId = lote.Id,
                ReferenciaLote = lote.Referencia,
                lote.Validade,
                artigo.Unidade,
                stock.Quantidade,
                stock.Versao
            };

        if (filtro.ArmazemId.HasValue)
            query = query.Where(e => e.ArmazemId == filtro.ArmazemId.Value);
        if (filtro.LocalizacaoId.HasValue)
            query = query.Where(e => e.LocalizacaoId == filtro.LocalizacaoId.Value);
        if (filtro.ArtigoId.HasValue)
            query = query.Where(e => e.ArtigoId == filtro.ArtigoId.Value);
        if (filtro.LoteId.HasValue)
            query = query.Where(e => e.LoteId == filtro.LoteId.Value);
        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var termo = filtro.Pesquisa.Trim().ToLowerInvariant();
            query = query.Where(e => e.NomeArtigo.ToLower().Contains(termo) ||
                e.ReferenciaLote.ToLower().Contains(termo) || e.CodigoLocalizacao.ToLower().Contains(termo));
        }

        var total = await query.LongCountAsync();
        var (saltar, tirar) = Paginacao.Calcular(filtro.NumeroPagina, filtro.TamanhoPagina, total);
        var itens = await query.OrderBy(e => e.ArtigoId).ThenBy(e => e.LoteId)
            .ThenBy(e => e.LocalizacaoId).ThenBy(e => e.StockLocalizacaoId)
            .Skip(saltar).Take(tirar)
            .Select(e => new PesquisaExistenciaResultado(e.StockLocalizacaoId, e.ArmazemId, e.LocalizacaoId,
                e.CodigoLocalizacao, e.LocalizacaoAtiva, e.ArtigoId, e.NomeArtigo, e.LoteId,
                e.ReferenciaLote, e.Validade, e.Unidade, e.Quantidade, e.Versao)).ToArrayAsync();

        return new(itens, filtro.NumeroPagina, filtro.TamanhoPagina, total);
    }
}
