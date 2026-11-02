using DockIn.Application.Models.Consultas;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Issue", "I030")]
[Trait("Area", "STK")]
public sealed class ConsultaInventarioRepositoryTests(PesquisaInventarioFixture fixture) : IClassFixture<PesquisaInventarioFixture>
{
    [Fact]
    [Trait("TestCase", "TC-IT-STK-3001")]
    public async Task ConsultarAsync_SemFiltros_DiscriminaLotesLocaisUnidadesEVersoes()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var repo = new ConsultaInventarioRepository(context);

        // Act
        var resultado = await repo.ConsultarAsync(new());

        // Assert
        resultado.Total.Should().Be(6);
        resultado.Itens.Select(e => e.StockLocalizacaoId).Should().Equal(1, 4, 2, 3, 5, 6);
        resultado.Itens[0].Versao.Should().Be(9007199254740993);
        resultado.Itens[1].Quantidade.Should().Be(0m);
        resultado.Itens[1].LocalizacaoAtiva.Should().BeFalse();
        resultado.Itens[3].Unidade.Should().Be(UnidadeMedida.Quilograma);
        resultado.Itens[3].Quantidade.Should().Be(1.25m);
        resultado.Itens[3].Validade.Should().Be(new DateOnly(2026, 1, 1));
        resultado.Itens[4].Quantidade.Should().Be(999999999999999.999m);
        resultado.Itens[4].Versao.Should().Be(long.MaxValue);
        resultado.Itens[5].Quantidade.Should().Be(0.001m);
        resultado.Itens[5].Validade.Should().BeNull();
        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3002")]
    [InlineData(10L, null, null, null, 4)]
    [InlineData(20L, null, null, null, 2)]
    [InlineData(null, 101L, null, null, 3)]
    [InlineData(null, null, 100L, null, 3)]
    [InlineData(null, null, null, 200L, 2)]
    [InlineData(10L, 102L, 100L, 200L, 1)]
    [InlineData(20L, 101L, null, null, 0)]
    [InlineData(null, 103L, null, null, 0)]
    [InlineData(null, null, 103L, null, 0)]
    [InlineData(9999L, null, null, null, 0)]
    public async Task ConsultarAsync_FiltrosIndividuaisOuCombinados_DevolveApenasCorrespondencias(
        long? armazem, long? local, long? artigo, long? lote, int total)
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var filtro = new FiltroInventario { ArmazemId = armazem, LocalizacaoId = local, ArtigoId = artigo, LoteId = lote };

        // Act
        var resultado = await new ConsultaInventarioRepository(context).ConsultarAsync(filtro);

        // Assert
        resultado.Total.Should().Be(total);
        resultado.Itens.Should().HaveCount(total);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3003")]
    [InlineData(" cAiXaS ", 3)]
    [InlineData(" fArInHa ", 1)]
    [InlineData("far-2026", 1)]
    [InlineData(" b%_ ", 2)]
    [InlineData("%", 2)]
    [InlineData("_", 2)]
    [InlineData("inexistente", 0)]
    [InlineData("   ", 6)]
    public async Task ConsultarAsync_PesquisaTextual_RespeitaTrimMaiusculasELiterais(string termo, int total)
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var resultado = await new ConsultaInventarioRepository(context).ConsultarAsync(new() { Pesquisa = termo });

        // Assert
        resultado.Total.Should().Be(total);
        resultado.Itens.Should().HaveCount(total);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3004")]
    [InlineData(1, new long[] { 1, 4 })]
    [InlineData(2, new long[] { 2, 3 })]
    [InlineData(3, new long[] { 5, 6 })]
    [InlineData(4, new long[] { })]
    public async Task ConsultarAsync_PaginasSucessivas_MantemOrdemETotal(int numero, long[] ids)
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var resultado = await new ConsultaInventarioRepository(context).ConsultarAsync(new() { NumeroPagina = numero, TamanhoPagina = 2 });

        // Assert
        resultado.Itens.Select(e => e.StockLocalizacaoId).Should().Equal(ids);
        resultado.Total.Should().Be(6);
        resultado.NumeroPagina.Should().Be(numero);
        resultado.TamanhoPagina.Should().Be(2);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3005")]
    [InlineData("caixas", null, 2)]
    [InlineData(" farINHa ", false, 1)]
    [InlineData("Sem stock", true, 1)]
    [InlineData("inexistente", null, 0)]
    public async Task ListarAsync_PesquisaDeArtigos_IncluiCatalogoSemExistencias(string pesquisa, bool? ativo, int total)
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var resultado = await new ArtigoRepository(context).ListarAsync(1, 30, pesquisa, ativo);

        // Assert
        resultado.Total.Should().Be(total);
        resultado.Itens.Should().HaveCount(total);
        context.ChangeTracker.Entries().Should().BeEmpty();
        (await context.StocksLocalizacao.CountAsync()).Should().Be(6);
    }
}
