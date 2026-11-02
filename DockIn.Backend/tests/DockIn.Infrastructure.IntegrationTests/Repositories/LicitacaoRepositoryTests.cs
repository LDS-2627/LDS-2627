using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class LicitacaoRepositoryTests
    : IClassFixture<PostgreSqlFixture>
{
    private readonly PostgreSqlFixture _fixture;

    public LicitacaoRepositoryTests(PostgreSqlFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConfirmarAsync_PersisteLicitacaoCompleta()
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

            var artigo = await transacao.ObterArtigoAsync(
                artigoId);

            Assert.NotNull(artigo);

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

            Assert.True(licitacaoId > 0);
        }

        await using var consulta = _fixture.CreateContext();

        var guardada = await consulta.Licitacoes
            .AsNoTracking()
            .SingleAsync(licitacao => licitacao.Id == licitacaoId);

        Assert.Equal(artigoId, guardada.ArtigoId);
        Assert.Equal(12.500m, guardada.QuantidadePretendida);
        Assert.Equal(gestorId, guardada.CriadaPorId);
        Assert.Equal(dataCriacao, guardada.DataCriacao);
        Assert.Equal(prazoSubmissao, guardada.PrazoSubmissao);
        Assert.Equal(EstadoLicitacao.Aberto, guardada.Estado);
    }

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
                var artigo = await transacao.ObterArtigoAsync(
                    artigoId);

                Assert.NotNull(artigo);

                var licitacao = Licitacao.Criar(
                    artigo.Id,
                    artigo.Unidade,
                    1m,
                    gestorId,
                    dataCriacao,
                    dataCriacao.AddDays(1));

                await transacao.GuardarAsync(licitacao);

                licitacaoId = licitacao.Id;

                Assert.True(licitacaoId > 0);
            }

            Assert.Empty(
                context.ChangeTracker.Entries<Licitacao>());
        }

        await using var consulta = _fixture.CreateContext();

        bool existe = await consulta.Licitacoes
            .AnyAsync(licitacao => licitacao.Id == licitacaoId);

        Assert.False(existe);
    }

    [Fact]
    public async Task ObterArtigoAsync_Inexistente_DevolveNull()
    {
        await using var context = _fixture.CreateContext();

        var repository = new LicitacaoRepository(context);

        await using var transacao = await repository.IniciarAsync();

        var artigo = await transacao.ObterArtigoAsync(-1);

        Assert.Null(artigo);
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