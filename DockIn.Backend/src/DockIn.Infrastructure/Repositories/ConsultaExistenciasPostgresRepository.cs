using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Persistence.Leitura;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.Repositories;

public sealed class ConsultaExistenciasPostgresRepository(ApplicationDbContext context) : IConsultaExistenciasRepository
{
    public async Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id)
        => await context.Set<LocalizacaoLeitura>().AsNoTracking()
            .Where(l => l.Id == id)
            .Select(l => new IdentificacaoConsultaDto(l.Id, l.ArmazemId, l.Codigo, l.Tipo, l.Ativa))
            .SingleOrDefaultAsync();

    public async Task<IReadOnlyList<ExistenciaConsulta>> ObterExistenciasAsync(long localizacaoId)
        => await (from stock in context.Set<StockLeitura>().AsNoTracking()
                  join lote in context.Set<LoteLeitura>().AsNoTracking() on stock.LoteId equals lote.Id
                  join artigo in context.Set<ArtigoLeitura>().AsNoTracking() on lote.ArtigoId equals artigo.Id
                  where stock.LocalizacaoId == localizacaoId
                  select new ExistenciaConsulta(stock.Id, stock.LocalizacaoId, artigo.Id, artigo.Nome,
                      artigo.Ativo, lote.Id, lote.Referencia, lote.Validade, stock.Quantidade,
                      artigo.UnidadeCodigo, stock.Versao)).ToArrayAsync();

    public async Task<IReadOnlyList<long>> ObterAdjacentesAsync(long localizacaoId, long armazemId)
        => await context.Set<LigacaoLeitura>().AsNoTracking()
            .Where(l => l.ArmazemId == armazemId &&
                (l.LocalizacaoAId == localizacaoId || l.LocalizacaoBId == localizacaoId))
            .Select(l => l.LocalizacaoAId == localizacaoId ? l.LocalizacaoBId : l.LocalizacaoAId)
            .Distinct().OrderBy(id => id).ToArrayAsync();
}
