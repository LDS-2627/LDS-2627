using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaExistenciasRepository(ApplicationDbContext context) : IConsultaExistenciasRepository
{
    public Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id)
    {
        return context.Localizacoes.AsNoTracking()
            .Where(localizacao => localizacao.Id == id)
            .Select(localizacao => new IdentificacaoConsultaDto(localizacao.Id, localizacao.ArmazemId,
                localizacao.Codigo, localizacao.Tipo, localizacao.Ativo))
            .SingleOrDefaultAsync();
    }

    public async Task<IReadOnlyList<ExistenciaConsulta>> ObterExistenciasAsync(long localizacaoId)
    {
        return await (from stock in context.Set<StockLeitura>().AsNoTracking()
                      join lote in context.Set<LoteLeitura>().AsNoTracking() on stock.LoteId equals lote.Id
                      join artigo in context.Artigos.AsNoTracking() on lote.ArtigoId equals artigo.Id
                      where stock.LocalizacaoId == localizacaoId
                      orderby lote.Id
                      select new ExistenciaConsulta(stock.Id, stock.LocalizacaoId, artigo.Id, artigo.Nome,
                          artigo.Ativo, lote.Id, lote.Referencia, lote.Validade, stock.Quantidade,
                          artigo.Unidade.ToString(), stock.Versao))
            .ToArrayAsync();
    }

    public async Task<IReadOnlyList<long>> ObterAdjacentesAsync(long localizacaoId, long armazemId)
    {
        return await context.Ligacoes.AsNoTracking()
            .Where(ligacao => ligacao.ArmazemId == armazemId &&
                              (ligacao.LocalizacaoAId == localizacaoId || ligacao.LocalizacaoBId == localizacaoId))
            .Select(ligacao => ligacao.LocalizacaoAId == localizacaoId ? ligacao.LocalizacaoBId : ligacao.LocalizacaoAId)
            .OrderBy(id => id)
            .ToArrayAsync();
    }
}
