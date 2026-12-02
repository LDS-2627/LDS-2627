using DockIn.Application.DTOs.Licitacoes;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models;
using DockIn.Application.Service;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Issue", "I037")]
[Trait("Area", "LIC")]
public sealed class EncerramentoLicitacaoTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateTimeOffset Criacao = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Encerramento = Criacao.AddHours(2);

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3709")]
    public async Task EncerrarAsync_ComPropostaDaLicitacao_PersisteResultadoCompleto()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var propostaId = await CriarPropostaAsync(dados.LicitacaoId, dados.LicitadorId);
        var justificacao = "Melhor relação entre valor e prazo";

        // Act
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, justificacao, propostaId);

        // Assert
        var guardada = await LerAsync(dados.LicitacaoId);
        guardada.Estado.Should().Be(EstadoLicitacao.Encerrado);
        guardada.EncerradaPorId.Should().Be(dados.GestorId);
        guardada.DataEncerramento.Should().Be(Encerramento);
        guardada.JustificacaoEncerramento.Should().Be(justificacao);
        guardada.PropostaSelecionadaId.Should().Be(propostaId);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3710")]
    public async Task EncerrarAsync_SemSelecao_PersisteResultadoSemProposta()
    {
        // Arrange
        var dados = await CriarDadosAsync();

        // Act
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Sem propostas adequadas", null);

        // Assert
        var guardada = await LerAsync(dados.LicitacaoId);
        guardada.Estado.Should().Be(EstadoLicitacao.Encerrado);
        guardada.EncerradaPorId.Should().Be(dados.GestorId);
        guardada.JustificacaoEncerramento.Should().Be("Sem propostas adequadas");
        guardada.PropostaSelecionadaId.Should().BeNull();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3711")]
    public async Task EncerrarAsync_ComPropostaDeOutraLicitacao_RecusaENaoAlteraEstado()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var outra = await CriarDadosAsync();
        var propostaDeOutra = await CriarPropostaAsync(outra.LicitacaoId, outra.LicitadorId);

        // Act
        var acao = () => EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Seleção inválida", propostaDeOutra);

        // Assert
        await acao.Should().ThrowAsync<PedidoInvalidoException>();
        var guardada = await LerAsync(dados.LicitacaoId);
        guardada.Estado.Should().Be(EstadoLicitacao.Aberto);
        guardada.EncerradaPorId.Should().BeNull();
        guardada.PropostaSelecionadaId.Should().BeNull();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3712")]
    public async Task ForeignKeyComposta_ComPropostaDeOutraLicitacao_BaseDeDadosRecusa()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var outra = await CriarDadosAsync();
        var propostaDeOutra = await CriarPropostaAsync(outra.LicitacaoId, outra.LicitadorId);
        await using var context = fixture.CreateContext();

        // Act
        var acao = () => context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE public.licitacao SET proposta_selecionada_id = {propostaDeOutra} WHERE id = {dados.LicitacaoId}");

        // Assert
        var erro = await acao.Should().ThrowAsync<PostgresException>();
        erro.Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3713")]
    public async Task ReceberProposta_LicitacaoEncerradaEmBaseDeDados_LancaLicitacaoEncerradaException()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Encerrada antes do prazo", null);
        var guardada = await LerAsync(dados.LicitacaoId);

        // Act
        var acao = () => guardada.ReceberProposta(dados.LicitadorId, 100m, 3, Encerramento.AddMinutes(1));

        // Assert
        acao.Should().Throw<LicitacaoEncerradaException>();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3714")]
    public async Task EncerrarAsync_ComSelecao_NaoCriaMovimentosNemStock()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var propostaId = await CriarPropostaAsync(dados.LicitacaoId, dados.LicitadorId);
        var movimentos = await ContarAsync("operacao_stock");
        var existencias = await ContarAsync("stock_localizacao");
        var lotes = await ContarAsync("lote");

        // Act
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Sem efeitos no stock", propostaId);

        // Assert
        (await ContarAsync("operacao_stock")).Should().Be(movimentos);
        (await ContarAsync("stock_localizacao")).Should().Be(existencias);
        (await ContarAsync("lote")).Should().Be(lotes);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3715")]
    public async Task ObterRecebidasAsync_DepoisDoEncerramento_IndicaApenasPropostaSelecionada()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var selecionadaId = await CriarPropostaAsync(dados.LicitacaoId, dados.LicitadorId);
        var outraId = await CriarPropostaAsync(dados.LicitacaoId, dados.LicitadorId);
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Melhor proposta", selecionadaId);
        await using var context = fixture.CreateContext();

        // Act
        var propostas = await new ConsultaPropostasRepository(context).ObterRecebidasAsync(dados.LicitacaoId);

        // Assert
        propostas.Should().ContainSingle(p => p.Id == selecionadaId && p.Selecionada);
        propostas.Should().ContainSingle(p => p.Id == outraId && !p.Selecionada);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-LIC-3716")]
    public async Task ObterPorIdAsync_LicitacaoEncerrada_DevolveResultadoConservado()
    {
        // Arrange
        var dados = await CriarDadosAsync();
        var propostaId = await CriarPropostaAsync(dados.LicitacaoId, dados.LicitadorId);
        await EncerrarAsync(dados.LicitacaoId, dados.GestorId, "Resultado a consultar", propostaId);
        await using var context = fixture.CreateContext();

        // Act
        var licitacao = await new LicitacaoRepository(context).ObterPorIdAsync(dados.LicitacaoId);

        // Assert
        licitacao.Should().NotBeNull();
        licitacao!.Estado.Should().Be(EstadoLicitacao.Encerrado);
        licitacao.PropostaSelecionadaId.Should().Be(propostaId);
        licitacao.JustificacaoEncerramento.Should().Be("Resultado a consultar");
    }

    private async Task EncerrarAsync(long licitacaoId, long gestorId, string justificacao, long? propostaId)
    {
        await using var context = fixture.CreateContext();
        var service = new LicitacaoService(
            new LicitacaoRepository(context),
            new AutorizacaoGestor(gestorId),
            new RelogioFixo(Encerramento));

        await service.EncerrarAsync(
            licitacaoId,
            new EncerrarLicitacaoDTO(justificacao, propostaId));
    }

    private async Task<Licitacao> LerAsync(long licitacaoId)
    {
        await using var context = fixture.CreateContext();
        return await context.Licitacoes.AsNoTracking().SingleAsync(l => l.Id == licitacaoId);
    }

    private async Task<long> ContarAsync(string tabela)
    {
        await using var context = fixture.CreateContext();
        await context.Database.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            $"SELECT COUNT(*) FROM public.{tabela}",
            (NpgsqlConnection)context.Database.GetDbConnection());
        return (long)(await comando.ExecuteScalarAsync())!;
    }

    private async Task<long> CriarPropostaAsync(long licitacaoId, long licitadorId)
    {
        await using var context = fixture.CreateContext();
        await using var transacao = await new LicitacaoRepository(context).IniciarAsync();
        var licitacao = await transacao.ObterLicitacaoComBloqueioAsync(licitacaoId);
        var proposta = licitacao!.ReceberProposta(licitadorId, 150.50m, 5, Criacao.AddHours(1));
        await transacao.AdicionarPropostaAsync(proposta);
        await transacao.ConfirmarAsync();
        return proposta.Id;
    }

    private async Task<(long LicitacaoId, long GestorId, long LicitadorId)> CriarDadosAsync()
    {
        await using ApplicationDbContext context = fixture.CreateContext();
        var sufixo = Guid.NewGuid().ToString("N");
        var artigo = Artigo.Criar("Artigo I037 " + sufixo, null, UnidadeMedida.Unidade, false, 0);
        var gestor = Utilizador.Criar("Gestor", $"gestor-{sufixo}@example.test", Perfil.GestorStock);
        var licitador = Utilizador.Criar("Licitador", $"licitador-{sufixo}@example.test", Perfil.Licitador);
        context.AddRange(artigo, gestor, licitador);
        await context.SaveChangesAsync();

        var licitacao = Licitacao.Criar(artigo.Id, artigo.Unidade, 1, gestor.Id, Criacao, Criacao.AddDays(1));
        context.Licitacoes.Add(licitacao);
        await context.SaveChangesAsync();

        return (licitacao.Id, gestor.Id, licitador.Id);
    }

    private sealed class AutorizacaoGestor(long gestorId) : IAutorizacao
    {
        public long ExigirLicitador() => throw new NotSupportedException();
        public void ExigirGestaoUtilizadores() => throw new AcessoNegadoException("Fora do cenário.");
        public void ExigirPesquisaInventario() => throw new AcessoNegadoException("Fora do cenário.");

        public void ExigirConsultaExistencias() => throw new AcessoNegadoException("Fora do cenário.");

        public void ExigirAlocacaoStock() => throw new AcessoNegadoException("Fora do cenário.");

        public long ExigirOperadorMobile() => throw new AcessoNegadoException("Fora do cenário.");

        public long ExigirGestaoLicitacoes() => gestorId;
    }

    private sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }
}
