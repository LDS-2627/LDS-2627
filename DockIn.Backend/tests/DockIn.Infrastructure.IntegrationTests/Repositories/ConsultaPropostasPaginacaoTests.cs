using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Issue", "I036")]
[Trait("Area", "LIC")]
public sealed class ConsultaPropostasPaginacaoTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3614")]
    public async Task ConsultarPaginas_ComMesmoInstante_DesempataPorIdEFiltraAutorNoSql()
    {
        // Arrange
        var (licitacaoId, licitadorId) = await CriarDadosAsync();
        var agora = Agora;
        await using (var context = fixture.CreateContext())
        {
            await using var tx = await new LicitacaoRepository(context).IniciarAsync();
            var licitacao = await tx.ObterLicitacaoComBloqueioAsync(licitacaoId);
            await tx.AdicionarPropostaAsync(licitacao!.ReceberProposta(licitadorId, 999999999999999.99m, int.MaxValue, agora));
            await tx.AdicionarPropostaAsync(licitacao.ReceberProposta(licitadorId, 0.01m, 1, agora));
            await tx.ConfirmarAsync();
        }

        await using var consulta = fixture.CreateContext();
        var repo = new ConsultaPropostasRepository(consulta);
        // Act
        var primeira = await repo.ObterPaginaDoLicitadorAsync(licitadorId, 1, 1);
        var segunda = await repo.ObterPaginaDoLicitadorAsync(licitadorId, 2, 1);
        var alheias = await repo.ObterPaginaDoLicitadorAsync(long.MaxValue, 1, 30);
        var recebidas = await repo.ObterPaginaRecebidasAsync(licitacaoId, 1, 30);
        var distante = await repo.ObterPaginaDoLicitadorAsync(licitadorId, int.MaxValue, 100);

        // Assert
        primeira.Total.Should().Be(2);
        primeira.Itens.Should().ContainSingle();
        segunda.Itens.Should().ContainSingle();
        primeira.Itens[0].Id.Should().BeGreaterThan(segunda.Itens[0].Id);
        segunda.Itens[0].ValorTotal.Should().Be(999999999999999.99m);
        alheias.Itens.Should().BeEmpty();
        alheias.Total.Should().Be(0);
        recebidas.Itens.Should().HaveCount(2);
        distante.Itens.Should().BeEmpty();
        distante.Total.Should().Be(2);
        consulta.ChangeTracker.Entries<Proposta>().Should().BeEmpty();

        // Act — licitação inexistente
        Func<Task> act = () => repo.ObterPaginaRecebidasAsync(long.MaxValue, 1, 30);
        // Assert
        await act.Should().ThrowExactlyAsync<DockIn.Application.Exceptions.NotFoundException>();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3615")]
    public async Task ObterLicitacaoComBloqueioAsync_ComTransacaoAberta_ImpedeOutroBloqueioAteDispose()
    {
        // Arrange
        var (licitacaoId, _) = await CriarDadosAsync();
        await using var primeiro = fixture.CreateContext();
        await using (var tx = await new LicitacaoRepository(primeiro).IniciarAsync())
        {
            // Act
            var licitacao = await tx.ObterLicitacaoComBloqueioAsync(licitacaoId);
            // Assert
            licitacao.Should().NotBeNull();
            // Arrange — segunda ligação à mesma linha
            await using var segundo = fixture.CreateContext();
            await segundo.Database.OpenConnectionAsync();
            // ADO permite observar o SQLSTATE sem o wrapper de falhas transitórias do EF.
            await using var comando = new NpgsqlCommand(
                "SELECT id FROM public.licitacao WHERE id = @id FOR UPDATE NOWAIT",
                (NpgsqlConnection)segundo.Database.GetDbConnection());
            comando.Parameters.AddWithValue("id", licitacaoId);
            // Act
            Func<Task> act = () => comando.ExecuteScalarAsync();
            // Assert
            var erro = await act.Should().ThrowExactlyAsync<PostgresException>();
            erro.Which.SqlState.Should().Be(PostgresErrorCodes.LockNotAvailable);
        }
        // Arrange — transação anterior terminada por DisposeAsync
        await using var livre = fixture.CreateContext();
        // Act
        // Act — após Dispose
        var resultado = await livre.Licitacoes
            .FromSqlInterpolated($"SELECT * FROM public.licitacao WHERE id = {licitacaoId} FOR UPDATE NOWAIT")
            .AsNoTracking().ToListAsync();
        // Assert
        resultado.Should().ContainSingle();
    }

    private async Task<(long LicitacaoId, long LicitadorId)> CriarDadosAsync()
    {
        await using var context = fixture.CreateContext();
        var sufixo = Guid.NewGuid().ToString("N");
        var artigo = Artigo.Criar("Artigo I036 " + sufixo, null, UnidadeMedida.Unidade, false, 0);
        var gestor = Utilizador.Criar("Gestor", $"gestor-{sufixo}@example.test", Perfil.GestorStock);
        var licitador = Utilizador.Criar("Licitador", $"licitador-{sufixo}@example.test", Perfil.Licitador);
        context.AddRange(artigo, gestor, licitador);
        await context.SaveChangesAsync();
        var agora = Agora;
        var licitacao = Licitacao.Criar(artigo.Id, artigo.Unidade, 1, gestor.Id, agora, agora.AddDays(1));
        context.Licitacoes.Add(licitacao);
        await context.SaveChangesAsync();
        // A inativação posterior do artigo não muda a elegibilidade da licitação.
        artigo.Desativar();
        await context.SaveChangesAsync();
        return (licitacao.Id, licitador.Id);
    }
}
