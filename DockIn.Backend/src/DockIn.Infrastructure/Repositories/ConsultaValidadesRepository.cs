using DockIn.Application.Abstractions;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Persistence.Leitura;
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
        ArgumentNullException.ThrowIfNull(politica);
        ArgumentNullException.ThrowIfNull(filtro);

        // Valida a paginação antes de executar a consulta.
        if (filtro.NumeroPagina < 1 ||
            filtro.TamanhoPagina is < 1 or > 100)
        {
            throw new ArgumentException(
                "Página inválida: número >= 1 e tamanho entre 1 e 100.");
        }

        var registosIgnorados =
            ((long)filtro.NumeroPagina - 1) * filtro.TamanhoPagina;

        if (registosIgnorados > int.MaxValue)
        {
            throw new ArgumentException(
                "O número da página ultrapassa o limite permitido.");
        }

        // Calcula o último dia incluído na janela de validade.
        var limite = politica.DataLimite;

        // Consulta as existências, lotes, artigos e localizações.
        // Não utiliza DTOs da API.
        var query =
            from stock in context.Set<StockLeitura>().AsNoTracking()
            join lote in context.Set<LoteLeitura>().AsNoTracking()
                on stock.LoteId equals lote.Id
            join artigo in context.Artigos.AsNoTracking()
                on lote.ArtigoId equals artigo.Id
            join local in context.Localizacoes.AsNoTracking()
                on stock.LocalizacaoId equals local.Id
            where lote.Validade.HasValue &&
                  lote.Validade.Value <= limite &&
                  (politica.IncluirQuantidadeZero ||
                   stock.Quantidade > 0) &&
                  (politica.IncluirExpirados ||
                   lote.Validade.Value >= politica.DataReferencia)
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

        // Filtra por armazém, se indicado.
        if (filtro.ArmazemId.HasValue)
        {
            query = query.Where(
                x => x.ArmazemId == filtro.ArmazemId.Value);
        }

        // Filtra por localização, se indicada.
        if (filtro.LocalizacaoId.HasValue)
        {
            query = query.Where(
                x => x.LocalizacaoId == filtro.LocalizacaoId.Value);
        }

        // Filtra por artigo, se indicado.
        if (filtro.ArtigoId.HasValue)
        {
            query = query.Where(
                x => x.ArtigoId == filtro.ArtigoId.Value);
        }

        // Filtra por lote, se indicado.
        if (filtro.LoteId.HasValue)
        {
            query = query.Where(
                x => x.LoteId == filtro.LoteId.Value);
        }

        // Pesquisa por nome do artigo, referência do lote
        // ou código da localização.
        if (!string.IsNullOrWhiteSpace(filtro.Pesquisa))
        {
            var pesquisa = filtro.Pesquisa.Trim().ToLowerInvariant();

            query = query.Where(
                x => x.Nome.ToLower().Contains(pesquisa) ||
                     x.Referencia.ToLower().Contains(pesquisa) ||
                     x.Codigo.ToLower().Contains(pesquisa));
        }

        // Conta todos os resultados antes da paginação.
        var total = await query.LongCountAsync(cancellationToken);

        // Ordenação estável para evitar resultados inconsistentes
        // entre páginas.
        var linhas = await query
            .OrderBy(x => x.Validade)
            .ThenBy(x => x.LoteId)
            .ThenBy(x => x.StockId)
            .Skip((int)registosIgnorados)
            .Take(filtro.TamanhoPagina)
            .ToArrayAsync(cancellationToken);

        // Converte os dados da consulta para o modelo interno
        // ValidadeResultado definido no M3 v02.
        var itens = linhas
            .Select(x => new ValidadeResultado(
                x.LoteId,
                x.ArtigoId,
                x.Nome,
                x.Referencia,
                x.Validade!.Value,
                x.ArmazemId,
                x.LocalizacaoId,
                x.Codigo,
                x.Unidade,
                x.Quantidade,
                politica.Expirado(x.Validade.Value)))
            .ToArray();

        // Devolve os resultados e os metadados da política.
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
