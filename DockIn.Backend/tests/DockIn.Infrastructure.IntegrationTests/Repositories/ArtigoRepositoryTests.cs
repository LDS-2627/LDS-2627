
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public class ArtigoRepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:18")
            .WithDatabase("dockin_tests")
            .WithUsername("dockin")
            .WithPassword("dockin_tests")
            .Build();

    private ApplicationDbContext _context = null!;
    private ArtigoRepository _repository = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _context = new ApplicationDbContext(options);

        // Requer migrations EF Core válidas para o esquema aprovado.
        await _context.Database.EnsureCreatedAsync();

        _repository = new ArtigoRepository(_context);
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task CT_ART_08_AdicionarArtigo_PersisteNaBaseDados()
    {
        // Arrange
        var artigo = CriarArtigo("Parafuso");

        // Act
        await _repository.AdicionarAsync(artigo);

        // Assert
        Assert.True(artigo.Id > 0);

        _context.ChangeTracker.Clear();

        var guardado = await _context.Artigos
            .AsNoTracking()
            .SingleAsync(a => a.Id == artigo.Id);

        Assert.Equal("Parafuso", guardado.Nome);
        Assert.Equal(UnidadeMedida.Unidade, guardado.Unidade);
        Assert.True(guardado.Ativo);
    }

    [Fact]
    public async Task CT_ART_08_ListarArtigos_DevolvePaginaETotal()
    {
        // Arrange
        await _repository.AdicionarAsync(CriarArtigo("Parafuso"));
        await _repository.AdicionarAsync(CriarArtigo("Porca"));
        await _repository.AdicionarAsync(CriarArtigo("Anilha"));

        // Act
        var (itens, total) = await _repository.ListarAsync(
            1,
            2,
            null,
            null);

        // Assert
        Assert.Equal(3, total);
        Assert.Equal(2, itens.Count());
    }

    [Fact]
    public async Task CT_ART_08_FiltrarPorEstado_DevolveApenasAtivos()
    {
        // Arrange
        var ativo = CriarArtigo("Parafuso");
        var inativo = CriarArtigo("Porca");

        inativo.Desativar();

        await _repository.AdicionarAsync(ativo);
        await _repository.AdicionarAsync(inativo);

        // Act
        var (itens, total) = await _repository.ListarAsync(
            1,
            30,
            null,
            true);

        // Assert
        Assert.Equal(1, total);
        Assert.Single(itens);
        Assert.All(itens, a => Assert.True(a.Ativo));
    }

    [Fact]
    public async Task CT_ART_15_PesquisarNome_IgnoraMaiusculas()
    {
        // Arrange
        await _repository.AdicionarAsync(
            CriarArtigo("Parafuso"));

        // Act
        var (itens, total) = await _repository.ListarAsync(
            1,
            30,
            "parafuso",
            null);

        // Assert
        Assert.Equal(1, total);
        Assert.Single(itens);
    }

    [Fact]
    public async Task CT_ART_05_ExisteNome_DetetaDuplicado()
    {
        // Arrange
        await _repository.AdicionarAsync(
            CriarArtigo("Parafuso"));

        // Act
        var resultado = await _repository.ExisteNomeAsync(
            "parafuso");

        // Assert
        Assert.True(resultado);
    }

    [Fact]
    public async Task AtualizarEstado_PreservaRegisto()
    {
        // Arrange
        var artigo = CriarArtigo("Parafuso");

        await _repository.AdicionarAsync(artigo);

        // Act
        artigo.Desativar();

        await _repository.AtualizarAsync(artigo);

        _context.ChangeTracker.Clear();

        // Assert
        var guardado = await _repository.ObterPorIdAsync(artigo.Id);

        Assert.NotNull(guardado);
        Assert.False(guardado.Ativo);
    }

    private static Artigo CriarArtigo(string nome)
    {
        return Artigo.Criar(
            nome,
            null,
            UnidadeMedida.Unidade,
            10m);
    }
}
