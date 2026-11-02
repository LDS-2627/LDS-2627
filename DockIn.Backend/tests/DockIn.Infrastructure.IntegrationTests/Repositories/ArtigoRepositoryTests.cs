using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public class ArtigoRepositoryTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private ApplicationDbContext _context = null!;
    private ArtigoRepository _repository = null!;

    public async Task InitializeAsync()
    {
        await fixture.LimparAsync();
        _context = fixture.CreateContext();
        _repository = new ArtigoRepository(_context);
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CT_ART_08_AdicionarArtigo_PersisteNaBaseDados(bool requerValidade)
    {
        // Arrange
        var artigo = CriarArtigo("Parafuso");
        artigo.AlterarExigenciaValidade(requerValidade);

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
        Assert.Equal(requerValidade, guardado.RequerValidade);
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

    [Fact]
    [Trait("TestCase", "TC-IT-ART-001")]
    [Trait("Area", "ART")]
    public async Task TemReferenciasAsync_QuandoArtigoNaoTemReferencias_DeveDevolverFalse()
    {
        // Arrange
        var artigo = CriarArtigo("Sem referências");
        await _repository.AdicionarAsync(artigo);

        // Act
        var temReferencias = await _repository.TemReferenciasAsync(artigo.Id);

        // Assert
        Assert.False(temReferencias);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-002")]
    [Trait("Area", "ART")]
    public async Task TemReferenciasAsync_QuandoArtigoTemLote_DeveDevolverTrue()
    {
        // Arrange
        var artigo = CriarArtigo("Com lote");
        await _repository.AdicionarAsync(artigo);
        await CriarLoteAsync(artigo);

        // Act
        var temReferencias = await _repository.TemReferenciasAsync(artigo.Id);

        // Assert
        Assert.True(temReferencias);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-003")]
    [Trait("Area", "ART")]
    public async Task TemReferenciasAsync_QuandoArtigoTemLicitacao_DeveDevolverTrue()
    {
        // Arrange
        var artigo = CriarArtigo("Com licitação");
        await _repository.AdicionarAsync(artigo);
        await CriarLicitacaoAsync(artigo);

        // Act
        var temReferencias = await _repository.TemReferenciasAsync(artigo.Id);

        // Assert
        Assert.True(temReferencias);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-103")]
    [Trait("Area", "ART")]
    public async Task TemLotesAsync_QuandoArtigoSoTemLicitacao_DeveDevolverFalse()
    {
        // Arrange
        var artigo = CriarArtigo("Só com licitação");
        await _repository.AdicionarAsync(artigo);
        await CriarLicitacaoAsync(artigo);

        // Act
        var temLotes = await _repository.TemLotesAsync(artigo.Id);

        // Assert
        Assert.False(temLotes);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-104")]
    [Trait("Area", "ART")]
    public async Task TemLotesAsync_QuandoArtigoTemLote_DeveDevolverTrue()
    {
        // Arrange
        var artigo = CriarArtigo("Com lote");
        await _repository.AdicionarAsync(artigo);
        await CriarLoteAsync(artigo);

        // Act
        var temLotes = await _repository.TemLotesAsync(artigo.Id);

        // Assert
        Assert.True(temLotes);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-004")]
    [Trait("Area", "ART")]
    public async Task TemReferenciasAsync_QuandoReferenciasSaoDeOutroArtigo_DeveDevolverFalse()
    {
        // Arrange
        var artigo = CriarArtigo("Sem referências próprias");
        var outro = CriarArtigo("Com referências");
        await _repository.AdicionarAsync(artigo);
        await _repository.AdicionarAsync(outro);
        await CriarLoteAsync(outro);
        await CriarLicitacaoAsync(outro);

        // Act
        var temReferencias = await _repository.TemReferenciasAsync(artigo.Id);

        // Assert
        Assert.False(temReferencias);
    }

    private async Task CriarLoteAsync(Artigo artigo)
    {
        var armazem = Armazem.Criar("Armazém", null);
        _context.Add(armazem);
        await _context.SaveChangesAsync();

        _context.Add(Lote.Criar(artigo, armazem, "L-001", null, new DateOnly(2026, 11, 1)));
        await _context.SaveChangesAsync();
    }

    private async Task CriarLicitacaoAsync(Artigo artigo)
    {
        var gestor = Utilizador.Criar("Gestor", "gestor@example.test", Perfil.GestorStock);
        _context.Add(gestor);
        await _context.SaveChangesAsync();

        var criacao = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        _context.Add(Licitacao.Criar(artigo.Id, artigo.Unidade, 1m, gestor.Id, criacao, criacao.AddDays(1)));
        await _context.SaveChangesAsync();
    }

    private static Artigo CriarArtigo(string nome)
    {
        return Artigo.Criar(
            nome,
            null,
            UnidadeMedida.Unidade,
            false,
            10m);
    }
}
