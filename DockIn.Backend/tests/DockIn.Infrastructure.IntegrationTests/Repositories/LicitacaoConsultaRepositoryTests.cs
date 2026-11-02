using System.Globalization;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class LicitacaoConsultaRepositoryTests
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private readonly PostgreSqlFixture _fixture;

    public LicitacaoConsultaRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.LimparAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3510")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComAbertasEEncerradas_DeveDevolverApenasAbertas()
    {
        // Arrange
        var (abertaId, _) = await CriarDadosAsync();

        await using var context = _fixture.CreateContext();
        var repository = new LicitacaoRepository(context);

        // Act
        var resultado = await repository.ConsultarAbertasAsync(1, 30);

        // Assert
        resultado.Total.Should().Be("1");
        resultado.Itens.Should().ContainSingle();

        var licitacao = resultado.Itens.Single();

        licitacao.Id.Should().Be(
            abertaId.ToString(CultureInfo.InvariantCulture));

        licitacao.NomeArtigo.Should().Be("Arroz I035");
        licitacao.Unidade.Should().Be("Quilograma");
        licitacao.Estado.Should().Be("Aberto");

        // A consulta preserva os dois processos.
        (await context.Licitacoes.CountAsync()).Should().Be(2);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3511")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ObterAbertaAsync_ComLicitacaoEncerrada_DeveDevolverNull()
    {
        // Arrange
        var (_, encerradaId) = await CriarDadosAsync();

        await using var context = _fixture.CreateContext();
        var repository = new LicitacaoRepository(context);

        // Act
        var resultado = await repository.ObterAbertaAsync(encerradaId);

        // Assert
        resultado.Should().BeNull();
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(int.MaxValue, 100)]
    [Trait("TestCase", "TC-IT-LIC-3512")]
    [Trait("Issue", "I035")]
    [Trait("Area", "LIC")]
    public async Task ConsultarAbertasAsync_ComPaginaAlemDoTotal_DeveDevolverPaginaVaziaETotalCorreto(
        int numeroPagina, int tamanhoPagina)
    {
        // Arrange
        await CriarDadosAsync();
        await using var context = _fixture.CreateContext();
        var repository = new LicitacaoRepository(context);

        // Act
        var resultado = await repository.ConsultarAbertasAsync(numeroPagina, tamanhoPagina);

        // Assert
        resultado.Itens.Should().BeEmpty();
        resultado.Total.Should().Be("1");
        resultado.NumeroPagina.Should().Be(numeroPagina);
        resultado.TamanhoPagina.Should().Be(tamanhoPagina);
        context.ChangeTracker.Entries<Licitacao>().Should().BeEmpty();
    }

    private async Task<(long AbertaId, long EncerradaId)> CriarDadosAsync()
    {
        await using var context = _fixture.CreateContext();

        var artigo = Artigo.Criar(
            "Arroz I035",
            null,
            UnidadeMedida.Quilograma,
            false,
            0m);

        var gestor = Utilizador.Criar(
            "Gestor I035",
            "gestor-i035@example.test",
            Perfil.GestorStock);

        context.Artigos.Add(artigo);
        context.Utilizadores.Add(gestor);

        await context.SaveChangesAsync();

        var dataCriacao = new DateTimeOffset(
            2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

        var aberta = Licitacao.Criar(
            artigo.Id,
            artigo.Unidade,
            12.5m,
            gestor.Id,
            dataCriacao,
            dataCriacao.AddDays(1));

        var encerrada = Licitacao.Criar(
            artigo.Id,
            artigo.Unidade,
            20m,
            gestor.Id,
            dataCriacao,
            dataCriacao.AddDays(1));

        context.Licitacoes.AddRange(aberta, encerrada);

        await context.SaveChangesAsync();

        // Prepara o estado no esquema do ZIP analisado,
        // que ainda não possui a operação de encerramento.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE public.licitacao SET estado = 'Encerrado' WHERE id = {encerrada.Id}");

        return (aberta.Id, encerrada.Id);
    }
}
