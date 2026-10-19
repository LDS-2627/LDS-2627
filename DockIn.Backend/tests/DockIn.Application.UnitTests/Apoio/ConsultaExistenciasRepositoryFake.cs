using DockIn.Application.Abstractions;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Models.Consultas;

namespace DockIn.Application.UnitTests.Apoio;

internal class ConsultaExistenciasRepositoryFake : IConsultaExistenciasRepository
{
    public List<IdentificacaoConsultaDto> Localizacoes { get; } = new();
    public List<ExistenciaConsulta> Existencias { get; } = new();
    public List<(long ArmazemId, long LocalizacaoAId, long LocalizacaoBId)> Ligacoes { get; } = new();
    public IReadOnlyList<long>? AdjacenciasForcadas { get; set; }

    public Task<IdentificacaoConsultaDto?> ObterLocalizacaoAsync(long id)
        => Task.FromResult(Localizacoes.SingleOrDefault(l => l.LocalizacaoId == id));

    public Task<IReadOnlyList<ExistenciaConsulta>> ObterExistenciasAsync(long id)
        => Task.FromResult<IReadOnlyList<ExistenciaConsulta>>(Existencias.Where(e => e.LocalizacaoId == id).ToList());

    public Task<IReadOnlyList<long>> ObterAdjacentesAsync(long id, long armazemId)
        => Task.FromResult(AdjacenciasForcadas ?? Ligacoes.Where(l => l.ArmazemId == armazemId &&
            (l.LocalizacaoAId == id || l.LocalizacaoBId == id))
            .Select(l => l.LocalizacaoAId == id ? l.LocalizacaoBId : l.LocalizacaoAId).ToList());
}
