using DockIn.Application.Interfaces;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaValidadesRepository(
    ApplicationDbContext context) : IConsultaValidadesRepository
{
    public async Task<PaginaValidades> ConsultarAsync(
        PoliticaValidade politica,
        FiltroInventario filtro,
        CancellationToken cancellationToken = default)
    {
        var limite = politica.DataLimite;

        var query =
            from artigo in context.Artigos.AsNoTracking()
            join lote in context.Lotes on artigo.Id equals lote.ArtigoId
            join stock in context.StocksLocalizacao on lote.Id equals stock.LoteId
            join local in context.Localizacoes on stock.LocalizacaoId equals local.Id
            where lote.Validade.HasValue &&
                  lote.Validade.Value <= limite &&
                  (politica.IncluirExpirados || lote.Validade.Value >= politica.DataReferencia) &&
                  (politica.IncluirQuantidadeZero || stock.Quantidade > 0)
            where (!filtro.ArtigoId.HasValue || artigo.Id == filtro.ArtigoId.Value) &&
                  (!filtro.LoteId.HasValue || lote.Id == filtro.LoteId.Value) &&
                  (!filtro.ArmazemId.HasValue || local.ArmazemId == filtro.ArmazemId.Value) &&
                  (!filtro.LocalizacaoId.HasValue || local.Id == filtro.LocalizacaoId.Value)
            select new { artigo, lote, stock, local };

        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var pesquisa = filtro.Pesquisa.Trim().ToLowerInvariant();

            query = query.Where(
                x => x.artigo.Nome.ToLower().Contains(pesquisa) ||
                     x.lote.Referencia.ToLower().Contains(pesquisa) ||
                     x.local.Codigo.ToLower().Contains(pesquisa));
        }

        var total = await query.LongCountAsync(cancellationToken);

        var itens = await query
            .OrderBy(x => x.lote.Validade)
            .ThenBy(x => x.lote.Id)
            .ThenBy(x => x.stock.Id)
            .Skip((filtro.NumeroPagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .Select(x => new ValidadeResultado(
                x.lote.Id,
                x.artigo.Id,
                x.artigo.Nome,
                x.lote.Referencia,
                x.lote.Validade!.Value,
                x.local.ArmazemId,
                x.local.Id,
                x.local.Codigo,
                x.artigo.Unidade,
                x.stock.Quantidade,
                x.lote.Validade.Value < politica.DataReferencia))
            .ToArrayAsync(cancellationToken);

        return new PaginaValidades(
            itens,
            filtro.NumeroPagina,
            filtro.TamanhoPagina,
            total,
            politica.DataReferencia,
            politica.AntecedenciaDias,
            politica.IncluirExpirados,
            politica.IncluirQuantidadeZero);
    }
}
