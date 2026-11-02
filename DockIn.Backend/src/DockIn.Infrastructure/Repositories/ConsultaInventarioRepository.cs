using DockIn.Application.Interfaces;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaInventarioRepository(ApplicationDbContext context) : IConsultaInventarioRepository
{
    public async Task<PaginaPesquisa<PesquisaExistenciaResultado>> ConsultarAsync(FiltroInventario filtro)
    {
        var query =
            from stock in context.StocksLocalizacao.AsNoTracking()
            join lote in context.Lotes on stock.LoteId equals lote.Id
            join artigo in context.Artigos on lote.ArtigoId equals artigo.Id
            join local in context.Localizacoes on stock.LocalizacaoId equals local.Id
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
        var itens = await query.OrderBy(e => e.ArtigoId).ThenBy(e => e.LoteId)
            .ThenBy(e => e.LocalizacaoId).ThenBy(e => e.StockLocalizacaoId)
            .Skip((filtro.NumeroPagina - 1) * filtro.TamanhoPagina).Take(filtro.TamanhoPagina)
            .Select(e => new PesquisaExistenciaResultado(e.StockLocalizacaoId, e.ArmazemId, e.LocalizacaoId,
                e.CodigoLocalizacao, e.LocalizacaoAtiva, e.ArtigoId, e.NomeArtigo, e.LoteId,
                e.ReferenciaLote, e.Validade, e.Unidade, e.Quantidade, e.Versao)).ToArrayAsync();
        return new(itens, filtro.NumeroPagina, filtro.TamanhoPagina, total);
    }
}
