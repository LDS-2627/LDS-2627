using DockIn.Application.Models.Consultas;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ValidadesFixture : PostgreSqlFixture
{
    protected override string Dados => "DadosValidades.sql";
}

public sealed class ConsultaValidadesRepositoryTests(ValidadesFixture fixture) : IClassFixture<ValidadesFixture>
{
    private static readonly PoliticaValidade Politica = new(new DateOnly(2026, 10, 20));

    [Fact]
    public async Task ConsultaPostgresRespeitaLimitesSemPerderLocalizacoesOuInativos()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaValidadesRepository(context);
        var pagina = await repo.ConsultarAsync(Politica, new FiltroInventario());
        Assert.Equal(4L, pagina.Total);
        Assert.Equal(new long[] { 200, 200, 201, 202 }, pagina.Itens.Select(x => x.LoteId));
        Assert.Equal(new long[] { 101, 102, 101, 101 }, pagina.Itens.Select(x => x.LocalizacaoId));
        Assert.Equal(new[] { true, true, false, false }, pagina.Itens.Select(x => x.Expirado));
        Assert.Equal(1.250m, pagina.Itens[3].Quantidade);
        Assert.Equal("Quilograma", pagina.Itens[3].Unidade.ToString());
        Assert.Equal("Farinha", pagina.Itens[3].NomeArtigo);
        Assert.Empty(context.ChangeTracker.Entries());
        Assert.Equal(7, await context.Set<DockIn.Infrastructure.Persistence.Leitura.StockLeitura>().CountAsync());
    }

    [Fact]
    public async Task ConsultaSegundaPagina()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaValidadesRepository(context);
        var primeira = await repo.ConsultarAsync(Politica, new FiltroInventario { TamanhoPagina = 2 });
        var segunda = await repo.ConsultarAsync(Politica, new FiltroInventario { NumeroPagina = 2, TamanhoPagina = 2 });
        Assert.Equal(4L, primeira.Total);
        Assert.Equal(4L, segunda.Total);
        Assert.Equal(new long[] { 201, 202 }, segunda.Itens.Select(x => x.LoteId));
    }

    [Fact]
    public async Task FiltraArmazemLocalizacaoArtigoELote()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaValidadesRepository(context);
        var filtro = await repo.ConsultarAsync(Politica, new FiltroInventario
        {
            ArmazemId = 20,
            LocalizacaoId = 102,
            ArtigoId = 100,
            LoteId = 200,
            Pesquisa = "EXP"
        });
        Assert.Equal(1L, filtro.Total);
        Assert.Equal(3m, Assert.Single(filtro.Itens).Quantidade);
    }

    [Fact]
    public async Task ArtigoInexistenteDevolveListaVazia()
    {
        await using var context = fixture.CreateContext();
        var repo = new ConsultaValidadesRepository(context);
        var vazio = await repo.ConsultarAsync(Politica, new FiltroInventario { ArtigoId = 999 });
        Assert.Equal(0L, vazio.Total);
        Assert.Empty(vazio.Itens);
    }
}
