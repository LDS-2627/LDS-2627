using DockIn.Application.Models;
using DockIn.Application.Models.Consultas;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ValidadesFixture : PostgreSqlFixture
{
    protected override string Dados => "DadosValidades.sql";
}

public sealed class ConsultaInventarioValidadesTests(ValidadesFixture fixture) : IClassFixture<ValidadesFixture>
{
    private static readonly PoliticaValidade Politica = new() { DataReferencia = new DateOnly(2026, 10, 20) };

    [Fact]
    public async Task ConsultaPostgresRespeitaLimitesSemPerderLocalizacoesOuInativos()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        var pagina = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario());
        Assert.Equal(4L, pagina.Total);
        Assert.Equal(new long[] { 200, 206, 201, 202 }, pagina.Itens.Select(x => x.LoteId));
        Assert.Equal(new long[] { 101, 102, 101, 101 }, pagina.Itens.Select(x => x.LocalizacaoId));
        Assert.Equal(new[] { true, true, false, false }, pagina.Itens.Select(x => x.Expirado));
        Assert.Equal(1.250m, pagina.Itens[3].Quantidade);
        Assert.Equal("Quilograma", pagina.Itens[3].Unidade.ToString());
        Assert.Equal("Farinha", pagina.Itens[3].NomeArtigo);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ArtigoSemExigenciaDeValidade_IncluiLotesDatadosEExcluiSemData()
    {
        await using var context = fixture.CreateContext();
        Assert.False((await context.Artigos.SingleAsync(a => a.Id == 100)).RequerValidade);
        var repo = new ConsultaInventario(context);

        var pagina = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario { ArtigoId = 100 });

        Assert.Equal(3L, pagina.Total);
        Assert.Equal(new long[] { 200, 206, 201 }, pagina.Itens.Select(x => x.LoteId));
        Assert.Equal(new[] { true, true, false }, pagina.Itens.Select(x => x.Expirado));
    }

    [Theory]
    [InlineData(false, false, 2)]
    [InlineData(true, false, 4)]
    [InlineData(true, true, 5)]
    public async Task AplicaOpcoesDaPoliticaSemAlterarLimites(bool incluirExpirados, bool incluirZero, long total)
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        var politica = Politica with
        {
            IncluirExpirados = incluirExpirados,
            IncluirQuantidadeZero = incluirZero
        };

        var pagina = await repo.ConsultarValidadesAsync(politica, new FiltroInventario());

        Assert.Equal(total, pagina.Total);
        Assert.Contains(pagina.Itens, item => item.Validade == politica.DataReferencia);
        Assert.Contains(pagina.Itens, item => item.Validade == politica.DataLimite);
        Assert.All(pagina.Itens, item =>
        {
            Assert.True(item.Validade <= politica.DataLimite);
            Assert.Equal(item.Validade < politica.DataReferencia, item.Expirado);
        });
    }

    [Fact]
    public async Task ConsultaSegundaPagina()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        var primeira = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario { TamanhoPagina = 2 });
        var segunda = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario { NumeroPagina = 2, TamanhoPagina = 2 });
        Assert.Equal(4L, primeira.Total);
        Assert.Equal(4L, segunda.Total);
        Assert.Equal(new long[] { 201, 202 }, segunda.Itens.Select(x => x.LoteId));
    }

    [Fact]
    public async Task FiltraArmazemLocalizacaoArtigoELote()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        var filtro = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario
        {
            ArmazemId = 20,
            LocalizacaoId = 102,
            ArtigoId = 100,
            LoteId = 206,
            Pesquisa = "EXP"
        });
        Assert.Equal(1L, filtro.Total);
        Assert.Equal(3m, Assert.Single(filtro.Itens).Quantidade);
    }

    [Fact]
    public async Task ArtigoInexistenteDevolveListaVazia()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventario(context);
        var vazio = await repo.ConsultarValidadesAsync(Politica, new FiltroInventario { ArtigoId = 999 });
        Assert.Equal(0L, vazio.Total);
        Assert.Empty(vazio.Itens);
    }
}
