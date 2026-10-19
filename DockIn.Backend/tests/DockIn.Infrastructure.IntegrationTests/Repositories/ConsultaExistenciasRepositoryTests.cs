using DockIn.Application.Dtos.Existencias;
using DockIn.Infrastructure.Repositories;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public class ConsultaExistenciasRepositoryTests
{
    [Fact]
    public async Task ConsultaEmMemoriaUsaApenasLigacoesDiretasDoArmazem()
    {
        var repo = new ConsultaExistenciasRepository(ligacoes: new[]
        {
            (10L, 1L, 2L), (10L, 2L, 3L), (20L, 1L, 4L)
        });
        Assert.Equal(new long[] { 2 }, (await repo.ObterAdjacentesAsync(1, 10)).ToArray());
        Assert.Empty(await repo.ObterAdjacentesAsync(99, 10));
    }

    [Fact]
    public async Task SnapshotNaoDependeDeAlteracoesPosterioresDaListaOrigem()
    {
        var locais = new List<IdentificacaoConsultaDto> { new(1, 10, "A", "Zona", true) };
        var repo = new ConsultaExistenciasRepository(locais);
        locais.Clear();
        Assert.NotNull(await repo.ObterLocalizacaoAsync(1));
    }
}
