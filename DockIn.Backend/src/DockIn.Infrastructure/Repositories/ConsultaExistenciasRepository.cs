using DockIn.Application.Dtos.Existencias;
using DockIn.Infrastructure.Persistence;
using DockIn.Application.Abstractions;
using DockIn.Application.Models.Consultas;
namespace DockIn.Infrastructure.Repositories;

/// <summary>Consulta temporária de snapshots em memória. Não escreve stock nem acede ao PostgreSQL.</summary>
public class ConsultaExistenciasRepository : IConsultaExistenciasRepository
{
    private readonly IdentificacaoConsultaDto[] _localizacoes;
    private readonly ExistenciaConsulta[] _existencias;
    private readonly (long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)[] _ligacoes;

    public ConsultaExistenciasRepository(DadosI024EmMemoria dados)
    {
        ArgumentNullException.ThrowIfNull(dados);
        _localizacoes = dados.Localizacoes;
        _existencias = dados.Existencias;
        _ligacoes = dados.Ligacoes;
        if (_localizacoes.GroupBy(l => l.LocalizacaoId).Any(g => g.Count() > 1))
            throw new DockIn.Domain.Exceptions.DadosConsultaInconsistentesException("Localizações duplicadas.");
    }

    public ConsultaExistenciasRepository(IEnumerable<IdentificacaoConsultaDto>? localizacoes = null,
        IEnumerable<ExistenciaConsulta>? existencias = null, IEnumerable<(long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)>? ligacoes = null)
        : this(new DadosI024EmMemoria(localizacoes, existencias, ligacoes)) { }

    public Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id)
        => Task.FromResult(_localizacoes.SingleOrDefault(l => l.LocalizacaoId == id));

    public Task<IReadOnlyList<ExistenciaConsulta>> ObterExistenciasAsync(long id)
        => Task.FromResult<IReadOnlyList<ExistenciaConsulta>>(_existencias.Where(e => e.LocalizacaoId == id).ToArray());

    public Task<IReadOnlyList<long>> ObterAdjacentesAsync(long id, long armazemId)
        => Task.FromResult<IReadOnlyList<long>>(_ligacoes.Where(l => l.ArmazemId == armazemId &&
            (l.LocalizacaoAId == id || l.LocalizacaoBId == id))
            .Select(l => l.LocalizacaoAId == id ? l.LocalizacaoBId : l.LocalizacaoAId).Distinct().ToArray());
}
