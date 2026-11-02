using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Service;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ConsultaExistenciasRepositoryTests(ConsultaExistenciasFixture fixture) : IClassFixture<ConsultaExistenciasFixture>
{
    [Fact]
    public async Task LeArtigosELotesPersistidosSemMisturarUnidades()
    {
        await using var context = fixture.CreateContext();
        var service = new ConsultaExistenciasService(new ConsultaInventario(context), new AutorizacaoTeste(), TimeProvider.System);
        var resultado = await service.ConsultarAsync(101);
        Assert.True(resultado.TemStock);
        Assert.Equal(3, resultado.Existencias.Count);
        Assert.Equal(new long[] { 200, 201, 202 }, resultado.Existencias.Select(e => e.LoteId));
        Assert.Equal(new[] { "Unidade", "Unidade", "Quilograma" }, resultado.Existencias.Select(e => e.Unidade));
        Assert.Equal(1.250m, resultado.Existencias[2].Quantidade);
        Assert.Equal(9007199254740993L, resultado.Existencias[0].Versao);
        Assert.False(resultado.Existencias[2].ArtigoAtivo);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task PreservaZeroInatividadeEAusenciaDeRegistos()
    {
        await using var context = fixture.CreateContext();
        var service = new ConsultaExistenciasService(new ConsultaInventario(context), new AutorizacaoTeste(), TimeProvider.System);
        var zero = await service.ConsultarAsync(102);
        Assert.False(zero.Ativa);
        Assert.False(zero.TemStock);
        Assert.True(zero.TemRegistos);
        Assert.Equal(0m, Assert.Single(zero.Existencias).Quantidade);
        var vazio = await service.ConsultarAsync(104);
        Assert.False(vazio.TemStock);
        Assert.False(vazio.TemRegistos);
        Assert.Empty(vazio.Existencias);
    }

    [Fact]
    public async Task AdjacenciasPersistidasSaoDiretasBidirecionaisEIsoladasPorArmazem()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        Assert.Equal(new long[] { 102 }, await repo.ObterAdjacentesAsync(101, 10));
        Assert.Equal(new long[] { 101, 103 }, await repo.ObterAdjacentesAsync(102, 10));
        Assert.Empty(await repo.ObterAdjacentesAsync(101, 20));
        Assert.Empty(await repo.ObterAdjacentesAsync(104, 10));
    }

    private sealed class AutorizacaoTeste : IAutorizacao
    {
        public void ExigirGestaoUtilizadores() => throw new NotSupportedException();
        public void ExigirConsultaExistencias() { }
        public void ExigirPesquisaInventario() => throw new NotSupportedException();
        public void ExigirAlocacaoStock() => throw new NotSupportedException();
        public long ExigirOperadorMobile() => throw new NotSupportedException();
    }

}
