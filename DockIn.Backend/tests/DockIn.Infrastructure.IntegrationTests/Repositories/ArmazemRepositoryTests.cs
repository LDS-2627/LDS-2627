using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ArmazemRepositoryTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private readonly PostgreSqlFixture _fixture = fixture;

    public Task InitializeAsync()
    {
        return _fixture.LimparAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Fact]
    public async Task AdicionarAsync_DevePersistirDadosEEstadoAtivo()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        var armazem = Armazem.Criar(
            "Armazém Norte",
            "Material de manutenção");

        // Act
        await repository.AdicionarAsync(armazem);

        // Assert
        Assert.True(armazem.Id > 0);

        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == armazem.Id);

        Assert.Equal("Armazém Norte", guardado.Nome);
        Assert.Equal("Material de manutenção", guardado.Descricao);
        Assert.True(guardado.Ativo);
    }

    [Fact]
    public async Task ObterPorIdAsync_SemRegisto_DeveDevolverNull()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        // Act
        var resultado = await repository.ObterPorIdAsync(42L);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public async Task AtualizarAsync_DeveAlterarDadosSemReativar()
    {
        // Arrange
        long id;

        await using (var preparacao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(preparacao);

            var armazem = Armazem.Criar(
                "Armazém Norte",
                "Descrição inicial");

            armazem.Inativar();

            await repository.AdicionarAsync(armazem);

            id = armazem.Id;
        }

        // Act
        await using (var alteracao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(alteracao);
            var armazem = await repository.ObterPorIdAsync(id);

            Assert.NotNull(armazem);
            Assert.False(armazem.Ativo);

            armazem.AlterarDados("Armazém Sul", null);

            await repository.AtualizarAsync(armazem);
        }

        // Assert
        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == id);

        Assert.Equal(id, guardado.Id);
        Assert.Equal("Armazém Sul", guardado.Nome);
        Assert.Null(guardado.Descricao);
        Assert.False(guardado.Ativo);
        Assert.Equal(1, await verificacao.Armazens.CountAsync());
    }

    [Fact]
    public async Task AlterarEstado_DevePreservarRegistoEPermitirReativacao()
    {
        // Arrange
        long id;

        await using (var preparacao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(preparacao);

            var armazem = Armazem.Criar(
                "Armazém Norte",
                "Descrição inicial");

            await repository.AdicionarAsync(armazem);

            id = armazem.Id;
        }

        // Act: inativar
        await using (var alteracao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(alteracao);
            var armazem = await repository.ObterPorIdAsync(id);

            Assert.NotNull(armazem);

            armazem.Inativar();

            await repository.AtualizarAsync(armazem);
        }

        // Confirmar persistência da inativação e reativar
        await using (var reativacao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(reativacao);
            var armazem = await repository.ObterPorIdAsync(id);

            Assert.NotNull(armazem);
            Assert.False(armazem.Ativo);
            Assert.Equal("Armazém Norte", armazem.Nome);
            Assert.Equal("Descrição inicial", armazem.Descricao);

            armazem.Ativar();

            await repository.AtualizarAsync(armazem);
        }

        // Assert
        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == id);

        Assert.True(guardado.Ativo);
        Assert.Equal("Armazém Norte", guardado.Nome);
        Assert.Equal("Descrição inicial", guardado.Descricao);
        Assert.Equal(1, await verificacao.Armazens.CountAsync());
    }

    [Fact]
    public async Task ListarAsync_DevePaginarComDesempatePorId()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        var ultimo = Armazem.Criar("Zeta", null);
        var primeiro = Armazem.Criar("Alfa", null);
        var segundo = Armazem.Criar("Alfa", null);

        await repository.AdicionarAsync(ultimo);
        await repository.AdicionarAsync(primeiro);
        await repository.AdicionarAsync(segundo);

        context.ChangeTracker.Clear();

        // Act
        var pagina1 = await repository.ListarAsync(1, 2, null, null);
        var pagina2 = await repository.ListarAsync(2, 2, null, null);

        // Assert
        Assert.Equal(3L, pagina1.Total);
        Assert.Equal(3L, pagina2.Total);

        Assert.Equal(
            new[] { primeiro.Id, segundo.Id },
            pagina1.Itens.Select(a => a.Id).ToArray());

        Assert.Equal(
            ultimo.Id,
            Assert.Single(pagina2.Itens).Id);

        Assert.Empty(context.ChangeTracker.Entries<Armazem>());
    }

    [Theory]
    [InlineData(true, 2L)]
    [InlineData(false, 1L)]
    [InlineData(null, 3L)]
    public async Task ListarAsync_DeveFiltrarAntesDeContarEPaginar(
        bool? ativo,
        long totalEsperado)
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        var norteA = Armazem.Criar("Norte A", null);
        var norteB = Armazem.Criar("Norte B", null);
        var norteC = Armazem.Criar("Norte C", null);
        var sul = Armazem.Criar("Sul", null);

        norteB.Inativar();

        await repository.AdicionarAsync(norteA);
        await repository.AdicionarAsync(norteB);
        await repository.AdicionarAsync(norteC);
        await repository.AdicionarAsync(sul);

        context.ChangeTracker.Clear();

        // Act
        var (itens, total) = await repository.ListarAsync(
            1,
            1,
            "  nOrTe  ",
            ativo);

        // Assert
        Assert.Equal(totalEsperado, total);

        var item = Assert.Single(itens);

        var idEsperado = ativo == false
            ? norteB.Id
            : norteA.Id;

        Assert.Equal(idEsperado, item.Id);

        if (ativo.HasValue)
        {
            Assert.Equal(ativo.Value, item.Ativo);
        }
    }

    [Theory]
    [InlineData("%", "Zona 100%", "Zona 1000")]
    [InlineData("_", "Zona_A", "ZonaXA")]
    public async Task ListarAsync_DevePesquisarCaracteresLiterais(
        string pesquisa,
        string nomeCorrespondente,
        string outroNome)
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        var correspondente = Armazem.Criar(nomeCorrespondente, null);
        var outro = Armazem.Criar(outroNome, null);

        await repository.AdicionarAsync(correspondente);
        await repository.AdicionarAsync(outro);

        // Act
        var (itens, total) = await repository.ListarAsync(
            1,
            30,
            pesquisa,
            null);

        // Assert
        Assert.Equal(1L, total);
        Assert.Equal(correspondente.Id, Assert.Single(itens).Id);
    }

    [Fact]
    public async Task ListarAsync_SemCorrespondencias_DeveDevolverTotalZero()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        await repository.AdicionarAsync(
            Armazem.Criar("Armazém Norte", null));

        // Act
        var (itens, total) = await repository.ListarAsync(
            1,
            30,
            "Sul",
            null);

        // Assert
        Assert.Empty(itens);
        Assert.Equal(0L, total);
        Assert.Equal(1, await context.Armazens.CountAsync());
    }

    [Fact]
    public async Task ListarAsync_ComBaseVazia_DeveDevolverTotalZero()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        // Act
        var (itens, total) = await repository.ListarAsync(
            1,
            30,
            null,
            null);

        // Assert
        Assert.Empty(itens);
        Assert.Equal(0L, total);
    }

    [Fact]
    public async Task ListarAsync_ComPaginaMuitoElevada_DevePreservarTotal()
    {
        // Arrange
        await using var context = _fixture.CreateContext();
        var repository = new ArmazemRepository(context);

        await repository.AdicionarAsync(
            Armazem.Criar("Armazém Norte", null));

        // Act
        var (itens, total) = await repository.ListarAsync(
            int.MaxValue,
            100,
            null,
            null);

        // Assert
        Assert.Empty(itens);
        Assert.Equal(1L, total);
    }
}