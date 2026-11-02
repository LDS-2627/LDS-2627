using System.Globalization;
using DockIn.Application.Dtos;
using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Interfaces;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaStockBaixoRepository(ApplicationDbContext context) : IConsultaStockBaixoRepository
{
    public async Task<PaginaDto<StockBaixoResultado>> ConsultarAsync(DateOnly dataReferencia,
        FiltroStockBaixoDto filtro, CancellationToken cancellationToken = default)
    {
        var totais =
            from stock in context.StocksLocalizacao.AsNoTracking()
            join lote in context.Lotes.AsNoTracking() on stock.LoteId equals lote.Id
            join local in context.Localizacoes.AsNoTracking() on stock.LocalizacaoId equals local.Id
            join armazem in context.Armazens.AsNoTracking() on local.ArmazemId equals armazem.Id
            where local.Ativo && armazem.Ativo &&
                  (!lote.Validade.HasValue || lote.Validade.Value >= dataReferencia)
            group stock by lote.ArtigoId into grupo
            select new { ArtigoId = grupo.Key, Total = grupo.Sum(x => x.Quantidade) };

        var query =
            from artigo in context.Artigos.AsNoTracking()
            join total in totais on artigo.Id equals total.ArtigoId into agregados
            from total in agregados.DefaultIfEmpty()
            where artigo.Ativo && (!filtro.ArtigoId.HasValue || artigo.Id == filtro.ArtigoId.Value)
            let disponivel = (decimal?)total.Total ?? 0m
            where disponivel < artigo.NivelMinimoStock
            select new { artigo.Id, artigo.Nome, artigo.Unidade, Disponivel = disponivel, artigo.NivelMinimoStock };

        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var pesquisa = filtro.Pesquisa.Trim().ToLowerInvariant();
            query = query.Where(x => x.Nome.ToLower().Contains(pesquisa));
        }

        var totalArtigos = await query.LongCountAsync(cancellationToken);
        var deslocamento = ((long)filtro.NumeroPagina - 1) * filtro.TamanhoPagina;
        if (deslocamento >= totalArtigos)
        {
            return new PaginaDto<StockBaixoResultado>([], filtro.NumeroPagina, filtro.TamanhoPagina,
                totalArtigos.ToString(CultureInfo.InvariantCulture));
        }

        var pagina = query.OrderBy(x => x.Id)
            .Select(x => new StockBaixoResultado(x.Id, x.Nome, x.Unidade, x.Disponivel, x.NivelMinimoStock));

        // Skip aceita int: compor saltos evita truncar um deslocamento long.
        // Continua a ser uma única query SQL, sem materializar resultados intermédios.
        while (deslocamento > int.MaxValue)
        {
            pagina = pagina.Skip(int.MaxValue);
            deslocamento -= int.MaxValue;
        }

        var itens = await pagina.Skip((int)deslocamento).Take(filtro.TamanhoPagina)
            .ToArrayAsync(cancellationToken);

        return new PaginaDto<StockBaixoResultado>(itens, filtro.NumeroPagina, filtro.TamanhoPagina,
            totalArtigos.ToString(CultureInfo.InvariantCulture));
    }
}
