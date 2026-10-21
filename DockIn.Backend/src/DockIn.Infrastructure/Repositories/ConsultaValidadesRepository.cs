using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Alertas;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaValidadesRepository(
    ApplicationDbContext context) : IConsultaValidadesRepository
{
    public async Task<PaginaValidadesDto> ConsultarAsync(
        PoliticaValidade politica,
        FiltroValidadesDto filtro,
        CancellationToken cancellationToken = default)
    {
        var limite = politica.DataLimite;

        var query =
            from stock in context.Set<StockLeitura>().AsNoTracking()
            join lote in context.Set<LoteLeitura>().AsNoTracking()
                on stock.LoteId equals lote.Id
            join artigo in context.Artigos.AsNoTracking()
                on lote.ArtigoId equals artigo.Id
            join local in context.Localizacoes.AsNoTracking()
                on stock.LocalizacaoId equals local.Id
            where stock.Quantidade > 0 &&
                  lote.Validade.HasValue &&
                  lote.Validade.Value <= limite
            select new
            {
                StockId = stock.Id,
                stock.Quantidade,
                LoteId = lote.Id,
                lote.Referencia,
                lote.Validade,
                ArtigoId = artigo.Id,
                artigo.Nome,
                artigo.Unidade,
                LocalizacaoId = local.Id,
                local.ArmazemId,
                local.Codigo
            };

        if (filtro.ArmazemId.HasValue)
        {
            query = query.Where(
                x => x.ArmazemId == filtro.ArmazemId.Value);
        }

        if (filtro.LocalizacaoId.HasValue)
        {
            query = query.Where(
                x => x.LocalizacaoId == filtro.LocalizacaoId.Value);
        }

        if (filtro.ArtigoId.HasValue)
        {
            query = query.Where(
                x => x.ArtigoId == filtro.ArtigoId.Value);
        }

        if (filtro.LoteId.HasValue)
        {
            query = query.Where(
                x => x.LoteId == filtro.LoteId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var pesquisa = filtro.Pesquisa.ToLowerInvariant();

            query = query.Where(
                x => x.Nome.ToLower().Contains(pesquisa) ||
                     x.Referencia.ToLower().Contains(pesquisa) ||
                     x.Codigo.ToLower().Contains(pesquisa));
        }

        var total = await query.LongCountAsync(cancellationToken);

        var registosIgnorados =
            (filtro.NumeroPagina - 1) * filtro.TamanhoPagina;

        var linhas = await query
            .OrderBy(x => x.Validade)
            .ThenBy(x => x.LoteId)
            .ThenBy(x => x.StockId)
            .Skip(registosIgnorados)
            .Take(filtro.TamanhoPagina)
            .ToArrayAsync(cancellationToken);

        var itens = linhas
            .Select(x => new ValidadeDto(
                x.LoteId,
                x.ArtigoId,
                x.Nome,
                x.Referencia,
                x.Validade!.Value,
                x.ArmazemId,
                x.LocalizacaoId,
                x.Codigo,
                x.Unidade.ToString(),
                x.Quantidade,
                politica.Expirado(x.Validade.Value)))
            .ToArray();

        return new PaginaValidadesDto(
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