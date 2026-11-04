using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Area", "LIC")]
public sealed class ParticipacoesLicitacaoTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [Trait("TestCase", "TC-IT-LIC-9901")]
    public async Task ObterParticipacoesAsync_LicitacaoEncerrada_DevolveResultadoSemParticipacoesDeTerceiros(
        int selecao, bool selecionada)
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var gestor = Utilizador.Criar("Gestor", $"g-{Guid.NewGuid()}@example.test", Perfil.GestorStock);
        var proprio = Utilizador.Criar("Próprio", $"p-{Guid.NewGuid()}@example.test", Perfil.Licitador);
        var outro = Utilizador.Criar("Outro", $"o-{Guid.NewGuid()}@example.test", Perfil.Licitador);
        var artigo = Artigo.Criar("Artigo", null, UnidadeMedida.Unidade, false, 0m);
        context.AddRange(gestor, proprio, outro, artigo);
        await context.SaveChangesAsync();
        var licitacao = Licitacao.Criar(artigo.Id, artigo.Unidade, 10m, gestor.Id, Agora, Agora.AddDays(1));
        var reservada = Licitacao.Criar(artigo.Id, artigo.Unidade, 20m, gestor.Id, Agora, Agora.AddDays(1));
        var aberta = Licitacao.Criar(artigo.Id, artigo.Unidade, 30m, gestor.Id, Agora, Agora.AddDays(1));
        context.AddRange(licitacao, reservada, aberta);
        await context.SaveChangesAsync();
        var proposta = licitacao.ReceberProposta(proprio.Id, 20m, 1, Agora);
        var segundaPropria = licitacao.ReceberProposta(proprio.Id, 21m, 2, Agora);
        var propostaOutro = licitacao.ReceberProposta(outro.Id, 19m, 3, Agora);
        context.AddRange(proposta, segundaPropria, propostaOutro,
            reservada.ReceberProposta(outro.Id, 30m, 4, Agora),
            aberta.ReceberProposta(proprio.Id, 40m, 5, Agora));
        await context.SaveChangesAsync();
        var escolhas = new Dictionary<int, Proposta?> { [0] = null, [1] = proposta, [2] = propostaOutro };
        licitacao.Encerrar(escolhas[selecao], "Decisão registada", gestor.Id, Agora.AddHours(1));
        reservada.Encerrar(null, "Decisão reservada", gestor.Id, Agora.AddHours(1));
        await context.SaveChangesAsync();
        var repository = new ConsultaPropostasRepository(context);

        // Act
        var pagina = await repository.ObterParticipacoesAsync(proprio.Id, 1, 30);

        // Assert
        pagina.Total.Should().Be(1);
        var participacao = pagina.Itens.Should().ContainSingle().Subject;
        participacao.LicitacaoId.Should().Be(licitacao.Id);
        participacao.Estado.Should().Be(EstadoLicitacao.Encerrado);
        participacao.DataEncerramento.Should().Be(Agora.AddHours(1));
        participacao.AlgumaPropostaMinhaSelecionada.Should().Be(selecionada);
        (await repository.ObterParticipacaoPorIdAsync(licitacao.Id, proprio.Id)).Should().Be(participacao);
        (await repository.ObterParticipacaoPorIdAsync(reservada.Id, proprio.Id)).Should().BeNull();
        (await repository.ObterParticipacaoPorIdAsync(aberta.Id, proprio.Id)).Should().BeNull();
        (await repository.ObterParticipacaoPorIdAsync(long.MaxValue, proprio.Id)).Should().BeNull();
    }
}
