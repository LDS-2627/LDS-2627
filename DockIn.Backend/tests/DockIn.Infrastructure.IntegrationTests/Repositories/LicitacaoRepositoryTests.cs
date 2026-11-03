using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;
using FluentAssertions;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class LicitacaoRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public LicitacaoRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Trait("TestCase", "TC-IT-LIC-47002")]
    [Fact]
    public async Task ConfirmarAsync_ComLicitacaoValida_PersisteDadosCompletos()
    {
        var (artigoId, gestorId) = await CriarDadosAsync();

        var dataCriacao = new DateTimeOffset(
            2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

        var prazoSubmissao = dataCriacao.AddDays(1);
        long licitacaoId;

        await using (var context = _fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);

            await using var transacao = await repository.IniciarAsync();

            var artigo = (await transacao.ObterArtigoAsync(
                artigoId))!;

            artigo.Should().NotBeNull();

            var licitacao = Licitacao.Criar(
                artigo.Id,
                artigo.Unidade,
                12.500m,
                gestorId,
                dataCriacao,
                prazoSubmissao);

            await transacao.GuardarAsync(licitacao);
            await transacao.ConfirmarAsync();

            licitacaoId = licitacao.Id;

            (licitacaoId > 0).Should().BeTrue();
        }

        await using var consulta = _fixture.CreateContext();

        var guardada = await consulta.Licitacoes
            .AsNoTracking()
            .SingleAsync(licitacao => licitacao.Id == licitacaoId);

        guardada.ArtigoId.Should().Be(artigoId);
        guardada.QuantidadePretendida.Should().Be(12.500m);
        guardada.CriadaPorId.Should().Be(gestorId);
        guardada.DataCriacao.Should().Be(dataCriacao);
        guardada.PrazoSubmissao.Should().Be(prazoSubmissao);
        guardada.Estado.Should().Be(EstadoLicitacao.Aberto);
    }

    [Trait("TestCase", "TC-IT-LIC-47001")]
    [Fact]
    public async Task DisposeAsync_SemConfirmacao_ReverteGravacao()
    {
        var (artigoId, gestorId) = await CriarDadosAsync();

        var dataCriacao = new DateTimeOffset(
            2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

        long licitacaoId;

        await using (var context = _fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);

            await using (var transacao = await repository.IniciarAsync())
            {
                var artigo = (await transacao.ObterArtigoAsync(
                    artigoId))!;

                artigo.Should().NotBeNull();

                var licitacao = Licitacao.Criar(
                    artigo.Id,
                    artigo.Unidade,
                    1m,
                    gestorId,
                    dataCriacao,
                    dataCriacao.AddDays(1));

                await transacao.GuardarAsync(licitacao);

                licitacaoId = licitacao.Id;

                (licitacaoId > 0).Should().BeTrue();
            }

            context.ChangeTracker.Entries<Licitacao>().Should().BeEmpty();
        }

        await using var consulta = _fixture.CreateContext();

        bool existe = await consulta.Licitacoes
            .AnyAsync(licitacao => licitacao.Id == licitacaoId);

        existe.Should().BeFalse();
    }

    private async Task<(long ArtigoId, long GestorId)> CriarDadosAsync()
    {
        await using var context = _fixture.CreateContext();

        string identificador = Guid.NewGuid().ToString("N");

        var artigo = Artigo.Criar(
            $"Artigo I034 {identificador}",
            null,
            UnidadeMedida.Quilograma,
            false,
            0m);

        var gestor = Utilizador.Criar(
            "Gestor I034",
            $"i034-{identificador}@example.test",
            Perfil.GestorStock);

        context.Artigos.Add(artigo);
        context.Utilizadores.Add(gestor);

        await context.SaveChangesAsync();

        return (artigo.Id, gestor.Id);
    }
}
