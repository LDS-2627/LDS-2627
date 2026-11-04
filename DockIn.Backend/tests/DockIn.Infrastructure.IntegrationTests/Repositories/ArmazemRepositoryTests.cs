using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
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

    [Trait("TestCase", "TC-IT-ARM-47010")]
    [Fact]
    public async Task AdicionarAsync_ComArmazemValido_PersisteDadosEEstadoAtivo()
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
        (armazem.Id > 0).Should().BeTrue();

        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == armazem.Id);

        guardado.Nome.Should().Be("Armazém Norte");
        guardado.Descricao.Should().Be("Material de manutenção");
        guardado.Ativo.Should().BeTrue();
    }

    [Trait("TestCase", "TC-IT-ARM-47009")]
    [Fact]
    public async Task AtualizarAsync_ComArmazemInativo_AlteraDadosSemReativar()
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
            var armazem = (await repository.ObterPorIdAsync(id))!;

            armazem.Should().NotBeNull();
            armazem.Ativo.Should().BeFalse();

            armazem.AlterarDados("Armazém Sul", null);

            await repository.AtualizarAsync(armazem);
        }

        // Assert
        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == id);

        guardado.Id.Should().Be(id);
        guardado.Nome.Should().Be("Armazém Sul");
        guardado.Descricao.Should().BeNull();
        guardado.Ativo.Should().BeFalse();
        (await verificacao.Armazens.CountAsync()).Should().Be(1);
    }

    [Trait("TestCase", "TC-IT-ARM-47008")]
    [Fact]
    public async Task AtualizarAsync_ComInativacaoEReativacao_PreservaRegisto()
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
            var armazem = (await repository.ObterPorIdAsync(id))!;

            armazem.Should().NotBeNull();

            armazem.Inativar();

            await repository.AtualizarAsync(armazem);
        }

        // Confirmar persistência da inativação e reativar
        await using (var reativacao = _fixture.CreateContext())
        {
            var repository = new ArmazemRepository(reativacao);
            var armazem = (await repository.ObterPorIdAsync(id))!;

            armazem.Should().NotBeNull();
            armazem.Ativo.Should().BeFalse();
            armazem.Nome.Should().Be("Armazém Norte");
            armazem.Descricao.Should().Be("Descrição inicial");

            armazem.Ativar();

            await repository.AtualizarAsync(armazem);
        }

        // Assert
        await using var verificacao = _fixture.CreateContext();

        var guardado = await verificacao.Armazens
            .AsNoTracking()
            .SingleAsync(a => a.Id == id);

        guardado.Ativo.Should().BeTrue();
        guardado.Nome.Should().Be("Armazém Norte");
        guardado.Descricao.Should().Be("Descrição inicial");
        (await verificacao.Armazens.CountAsync()).Should().Be(1);
    }

    [Trait("TestCase", "TC-IT-ARM-47007")]
    [Fact]
    public async Task ListarAsync_ComNomesRepetidos_PaginaComDesempatePorId()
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
        pagina1.Total.Should().Be(3L);
        pagina2.Total.Should().Be(3L);

        pagina1.Itens.Select(a => a.Id).ToArray().Should().Equal(new[] { primeiro.Id, segundo.Id });

        pagina2.Itens.Should().ContainSingle().Which.Id.Should().Be(ultimo.Id);

        context.ChangeTracker.Entries<Armazem>().Should().BeEmpty();
    }

    [Trait("TestCase", "TC-IT-ARM-47006")]
    [Fact]
    public async Task ListarAsync_ComFiltroAtivo_FiltraAntesDeContarEPaginar()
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
            true);

        // Assert
        total.Should().Be(2L);

        var item = itens.Should().ContainSingle().Which;

        var idEsperado = norteA.Id;

        item.Id.Should().Be(idEsperado);

        item.Ativo.Should().Be(true);
    }

    [Trait("TestCase", "TC-IT-ARM-47005")]
    [Fact]
    public async Task ListarAsync_ComFiltroInativo_FiltraAntesDeContarEPaginar()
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
            false);

        // Assert
        total.Should().Be(1L);

        var item = itens.Should().ContainSingle().Which;

        var idEsperado = norteB.Id;

        item.Id.Should().Be(idEsperado);

        item.Ativo.Should().Be(false);
    }

    [Trait("TestCase", "TC-IT-ARM-47004")]
    [Fact]
    public async Task ListarAsync_SemFiltroDeEstado_FiltraAntesDeContarEPaginar()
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
            null);

        // Assert
        total.Should().Be(3L);

        var item = itens.Should().ContainSingle().Which;

        var idEsperado = norteA.Id;

        item.Id.Should().Be(idEsperado);
    }

    [Trait("TestCase", "TC-IT-ARM-47003")]
    [Theory]
    [InlineData("%", "Zona 100%", "Zona 1000")]
    [InlineData("_", "Zona_A", "ZonaXA")]
    public async Task ListarAsync_ComMetacarateresNaPesquisa_ProcuraCaracteresLiterais(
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
        total.Should().Be(1L);
        itens.Should().ContainSingle().Which.Id.Should().Be(correspondente.Id);
    }

    [Trait("TestCase", "TC-IT-ARM-47002")]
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
        itens.Should().BeEmpty();
        total.Should().Be(0L);
        (await context.Armazens.CountAsync()).Should().Be(1);
    }

    [Trait("TestCase", "TC-IT-ARM-47001")]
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
        itens.Should().BeEmpty();
        total.Should().Be(1L);
    }
}
