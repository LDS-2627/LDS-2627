using DockIn.Application.Dtos.Alertas;
using DockIn.Application.Models.Consultas;
using DockIn.Domain.Enums;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Issue", "I029")]
[Trait("Area", "STK")]
public sealed class ConsultaStockBaixoRepositoryTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateOnly Referencia = new(2026, 10, 30);

    private const string Dados = """
        INSERT INTO public.armazem (id,nome,ativo) VALUES (10,'Norte',true),(20,'Sul',true),(30,'Inativo',false);
        INSERT INTO public.localizacao (id,armazem_id,codigo,tipo,ativa) VALUES
          (101,10,'A','Zona',true),(102,10,'B','Zona',true),(103,20,'C','Zona',true),
          (104,10,'D','Zona',false),(105,30,'E','Zona',true);
        INSERT INTO public.artigo (id,nome,unidade_codigo,nivel_minimo_stock,ativo,requer_validade) VALUES
          (1,'Farinha','Quilograma',2.002,true,false),(2,'Sem stock','Unidade',1,true,false),
          (3,'Inativo','Unidade',1,false,false),(4,'Zero','Unidade',0,true,false);
        INSERT INTO public.lote (id,artigo_id,armazem_id,referencia,validade) VALUES
          (201,1,10,'Sem validade',NULL),(202,1,10,'Hoje','2026-10-30'),
          (203,1,20,'Outro armazem','2026-10-31'),(204,1,10,'Expirado','2026-10-29'),
          (205,1,30,'Armazem inativo',NULL);
        INSERT INTO public.stock_localizacao (id,localizacao_id,lote_id,quantidade,versao) VALUES
          (1,101,201,0.251,1),(2,102,202,0.750,1),(3,103,203,1.000,1),
          (4,101,204,90,1),(5,104,201,80,1),(6,105,205,70,1);
        """;

    [Theory]
    [InlineData("2.002", true)]
    [InlineData("2.001", false)]
    [InlineData("2.000", false)]
    [Trait("TestCase", "TC-IT-STK-2901")]
    public async Task ConsultarAsync_StockGlobal_RespeitaMinimoEstritoEPrecisao(string minimo, bool alerta)
    {
        // Arrange
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(Dados);
        var valor = decimal.Parse(minimo, System.Globalization.CultureInfo.InvariantCulture);
        await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE public.artigo SET nivel_minimo_stock={valor} WHERE id=1");
        var repo = new ConsultaStockBaixoRepository(context);
        StockBaixoResultado[] esperados = alerta
            ? [new(1, "Farinha", UnidadeMedida.Quilograma, 2.001m, valor)]
            : [];

        // Act
        var pagina = await repo.ConsultarAsync(Referencia, new FiltroStockBaixoDto { ArtigoId = 1 });

        // Assert
        pagina.Total.Should().Be(alerta ? "1" : "0");
        pagina.Itens.Should().HaveCount(alerta ? 1 : 0);
        pagina.Itens.Should().BeEquivalentTo(esperados, options => options.WithStrictOrdering());
        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-2902")]
    public async Task ConsultarAsync_ElegibilidadeEPaginacao_IncluiZeroEContaAntesDePaginar()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(Dados);
        var repo = new ConsultaStockBaixoRepository(context);

        // Act
        var primeira = await repo.ConsultarAsync(Referencia, new FiltroStockBaixoDto { TamanhoPagina = 1 });
        var segunda = await repo.ConsultarAsync(Referencia, new FiltroStockBaixoDto { TamanhoPagina = 1, NumeroPagina = 2 });
        var vazia = await repo.ConsultarAsync(Referencia, new FiltroStockBaixoDto { NumeroPagina = 3, TamanhoPagina = 1 });
        var pesquisa = await repo.ConsultarAsync(Referencia, new FiltroStockBaixoDto { Pesquisa = "FARINHA" });

        // Assert
        primeira.Total.Should().Be("2");
        primeira.Itens.Should().ContainSingle().Which.ArtigoId.Should().Be(1);
        primeira.Itens.Single().TotalDisponivel.Should().Be(2.001m);
        segunda.Total.Should().Be("2");
        segunda.Itens.Should().ContainSingle().Which.ArtigoId.Should().Be(2);
        segunda.Itens.Single().TotalDisponivel.Should().Be(0m);
        vazia.Total.Should().Be("2");
        vazia.Itens.Should().BeEmpty();
        pesquisa.Total.Should().Be("1");
        pesquisa.Itens.Should().ContainSingle().Which.ArtigoId.Should().Be(1);
        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-2904")]
    public async Task ConsultarAsync_DeslocamentoSuperiorAIntMaxValue_DevolveVazioComTotalCorreto()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(Dados);
        var repo = new ConsultaStockBaixoRepository(context);

        // Act
        var pagina = await repo.ConsultarAsync(Referencia,
            new FiltroStockBaixoDto { NumeroPagina = int.MaxValue, TamanhoPagina = 100 });

        // Assert
        pagina.NumeroPagina.Should().Be(int.MaxValue);
        pagina.TamanhoPagina.Should().Be(100);
        pagina.Total.Should().Be("2");
        pagina.Itens.Should().BeEmpty();
        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-2905")]
    public async Task Skip_DeslocamentosCompostos_ExecutaSemOverflowNoPostgreSql()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(Dados);
        // Valida a tradução do provider usada quando o deslocamento long exige vários Skip.
        var query = context.Artigos.AsNoTracking().OrderBy(x => x.Id)
            .Skip(int.MaxValue).Skip(100).Take(1);

        // Act
        var artigos = await query.ToArrayAsync();

        // Assert
        artigos.Should().BeEmpty();
        context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-2903")]
    public async Task ConsultarAsync_AlteracaoPersistida_RefleteNovoStockSemAlterarHistorico()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync(Dados);
        var repo = new ConsultaStockBaixoRepository(context);
        var filtro = new FiltroStockBaixoDto { ArtigoId = 1 };
        var antes = await repo.ConsultarAsync(Referencia, filtro);
        await context.Database.ExecuteSqlRawAsync("UPDATE public.stock_localizacao SET quantidade=1.001,versao=2 WHERE id=3");

        // Act
        var depois = await repo.ConsultarAsync(Referencia, filtro);

        // Assert
        antes.Itens.Should().ContainSingle().Which.TotalDisponivel.Should().Be(2.001m);
        depois.Itens.Should().BeEmpty();
        (await context.StocksLocalizacao.SingleAsync(x => x.Id == 3)).Quantidade.Should().Be(1.001m);
        (await context.StocksLocalizacao.CountAsync()).Should().Be(6);
        (await context.Set<DockIn.Domain.Models.OperacaoStock>().CountAsync()).Should().Be(0);
    }
}
