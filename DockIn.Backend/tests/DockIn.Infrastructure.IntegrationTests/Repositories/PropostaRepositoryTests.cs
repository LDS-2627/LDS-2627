using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Issue", "I036"), Trait("Area", "LIC")]
public sealed class PropostaRepositoryTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact, Trait("TestCase", "TC-IT-LIC-3610")]
    public async Task ConfirmarAsync_ComDuasPropostasDoMesmoLicitador_PersisteDadosCompletos()
    {
        // Arrange
        var (licitacaoId, licitadorId) = await CriarDadosAsync();
        long primeiraId;
        long segundaId;
        await using (var context = fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);
            await using var transacao = await repository.IniciarAsync();
            var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
            licitacao.Should().NotBeNull();
            // Act
            var primeira = licitacao!.ReceberProposta(licitadorId, 4850.01m, 15, Agora);
            var segunda = licitacao.ReceberProposta(licitadorId, 4800m, int.MaxValue, Agora.AddSeconds(1));
            await transacao.AdicionarPropostaAsync(primeira);
            await transacao.AdicionarPropostaAsync(segunda);
            await transacao.ConfirmarAsync();
            primeiraId = primeira.Id;
            segundaId = segunda.Id;
        }
        // Assert: novo contexto consulta a base real, sem ChangeTracker anterior.
        await using var consulta = fixture.CreateContext();
        var propostas = await consulta.Set<Proposta>().AsNoTracking()
            .Where(p => p.LicitacaoId == licitacaoId).OrderBy(p => p.Id).ToListAsync();
        propostas.Should().HaveCount(2);
        primeiraId.Should().BePositive();
        segundaId.Should().BePositive().And.NotBe(primeiraId);
        propostas.Should().OnlyContain(p => p.LicitadorId == licitadorId);
        propostas[0].ValorTotal.Should().Be(4850.01m);
        propostas[0].PrazoEntregaDias.Should().Be(15);
        propostas[0].DataSubmissao.Should().Be(Agora);
        propostas[1].ValorTotal.Should().Be(4800m);
        propostas[1].PrazoEntregaDias.Should().Be(int.MaxValue);
        propostas[1].DataSubmissao.Should().Be(Agora.AddSeconds(1));
        var guardada = await consulta.Licitacoes.AsNoTracking().SingleAsync(l => l.Id == licitacaoId);
        guardada.Estado.Should().Be(EstadoLicitacao.Aberto);
        guardada.QuantidadePretendida.Should().Be(10m);
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3611")]
    public async Task DisposeAsync_SemConfirmar_NaoDeixaPropostaParcial()
    {
        // Arrange
        var (licitacaoId, licitadorId) = await CriarDadosAsync();
        await using (var context = fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);
            await using var transacao = await repository.IniciarAsync();
            var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
            // Act
            await transacao.AdicionarPropostaAsync(licitacao!.ReceberProposta(licitadorId, 1m, 1, Agora));
        }
        // Assert
        await using var consulta = fixture.CreateContext();
        (await consulta.Set<Proposta>().AnyAsync(p => p.LicitacaoId == licitacaoId)).Should().BeFalse();
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3612")]
    public async Task ReceberProposta_NoPrazo_NaoPersisteRegistosParciais()
    {
        // Arrange
        var (licitacaoId, licitadorId) = await CriarDadosAsync();
        await using (var context = fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);
            await using var transacao = await repository.IniciarAsync();
            var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
            // Act
            Action act = () => licitacao!.ReceberProposta(licitadorId, 1m, 1, Agora.AddDays(1));
            // Assert
            act.Should().Throw<InvalidOperationException>();
        }
        await using var consulta = fixture.CreateContext();
        (await consulta.Set<Proposta>().AnyAsync(p => p.LicitacaoId == licitacaoId)).Should().BeFalse();
    }

    [Fact, Trait("TestCase", "TC-IT-LIC-3613")]
    public async Task ObterDoLicitadorPorIdAsync_ComPropostaDeOutroLicitador_NaoDevolveDados()
    {
        // Arrange
        var (licitacaoId, licitadorB) = await CriarDadosAsync();
        var (_, licitadorA) = await CriarDadosAsync();
        long propostaId;
        await using (var context = fixture.CreateContext())
        {
            var repository = new LicitacaoRepository(context);
            await using var transacao = await repository.IniciarAsync();
            var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
            var proposta = licitacao!.ReceberProposta(licitadorB, 1m, 1, Agora);
            await transacao.AdicionarPropostaAsync(proposta);
            await transacao.ConfirmarAsync();
            propostaId = proposta.Id;
        }
        await using var consulta = fixture.CreateContext();
        var consultas = new ConsultaPropostasRepository(consulta);
        // Act
        var alheia = await consultas.ObterDoLicitadorPorIdAsync(propostaId, licitadorA);
        var propria = await consultas.ObterDoLicitadorPorIdAsync(propostaId, licitadorB);
        var listaA = await consultas.ObterDoLicitadorAsync(licitadorA);
        var listaB = await consultas.ObterDoLicitadorAsync(licitadorB);
        var recebidas = await consultas.ObterRecebidasAsync(licitacaoId);
        // Assert
        alheia.Should().BeNull();
        propria.Should().NotBeNull();
        propria!.LicitadorId.Should().Be(licitadorB);
        listaA.Should().BeEmpty();
        listaB.Should().ContainSingle(p => p.Id == propostaId && p.LicitadorId == licitadorB);
        recebidas.Should().ContainSingle(p => p.Id == propostaId && p.LicitadorId == licitadorB);
    }
    private async Task<(long LicitacaoId, long LicitadorId)> CriarDadosAsync()
    {
        await using var context = fixture.CreateContext();
        var sufixo = Guid.NewGuid().ToString("N");
        var artigo = Artigo.Criar($"Artigo I036 {sufixo}", null, UnidadeMedida.Quilograma, false, 0m);
        var gestor = Utilizador.Criar("Gestor I036", $"gestor-{sufixo}@example.test", Perfil.GestorStock);
        var licitador = Utilizador.Criar("Licitador I036", $"licitador-{sufixo}@example.test", Perfil.Licitador);
        context.Artigos.Add(artigo);
        context.Utilizadores.AddRange(gestor, licitador);
        await context.SaveChangesAsync();
        var licitacao = Licitacao.Criar(artigo.Id, artigo.Unidade, 10m, gestor.Id, Agora.AddDays(-1), Agora.AddDays(1));
        context.Licitacoes.Add(licitacao);
        await context.SaveChangesAsync();
        return (licitacao.Id, licitador.Id);
    }
}
