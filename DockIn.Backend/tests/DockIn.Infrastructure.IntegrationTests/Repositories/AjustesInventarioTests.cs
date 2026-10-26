using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class AjustesInventarioTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 26, 12, 0, 0, TimeSpan.Zero);
    private long _localId;
    private long _loteId;
    private long _operadorId;
    private long _outroOperadorId;

    public async Task InitializeAsync()
    {
        await fixture.LimparAsync();
        await using var context = fixture.CreateContext();
        var armazem = Armazem.Criar("Central", null);
        var artigo = Artigo.Criar("Óleo", null, UnidadeMedida.Litro, false, 0);
        var operador = Utilizador.Criar("Operador", "op@teste.local", "hash", Perfil.Operador);
        var outro = Utilizador.Criar("Outro", "outro@teste.local", "hash", Perfil.Operador);
        context.AddRange(armazem, artigo, operador, outro);
        await context.SaveChangesAsync();
        var local = Localizacao.Criar(armazem.Id, "A", "Zona");
        var lote = Lote.Criar(artigo, armazem, "L", new DateOnly(2026, 1, 1), new DateOnly(2025, 12, 1));
        context.AddRange(local, lote);
        await context.SaveChangesAsync();
        var stock = StockLocalizacao.CriarVazio(local.Id, lote.Id);
        context.Add(stock);
        await context.SaveChangesAsync();
        stock.RegistarEntrada(10m, lote, artigo, operador.Id, new DateTimeOffset(2025, 12, 2, 12, 0, 0, TimeSpan.Zero));
        // O cenário tem stock já registado, artigo/armazém/localização inativos e lote expirado.
        artigo.Desativar();
        armazem.Inativar();
        local.Inativar();
        await context.SaveChangesAsync();
        _localId = local.Id;
        _loteId = lote.Id;
        _operadorId = operador.Id;
        _outroOperadorId = outro.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private AjusteInventarioService Service(ApplicationDbContext context, long? operador = null) =>
        new(new InventarioRepository(context), new OperadorFixo(operador ?? _operadorId), new RelogioFixo());

    private RegistarAjusteDto Pedido(decimal quantidade = 8.125m, long versao = 1) =>
        new(_localId, _loteId, quantidade, "  Contagem física  ", versao);

    private async Task VerificarAsync(decimal quantidade, long versao, int movimentos)
    {
        await using var context = fixture.CreateContext();
        var stock = await context.StocksLocalizacao.SingleAsync(s => s.LocalizacaoId == _localId && s.LoteId == _loteId);
        Assert.Equal(quantidade, stock.Quantidade);
        Assert.Equal(versao, stock.Versao);
        Assert.Equal(movimentos, await context.Set<OperacaoStock>().CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(8.125)]
    [InlineData(12.5)]
    public async Task Ajuste_InativosEExpirado_GravaStockEMovimento(double quantidade)
    {
        await using var context = fixture.CreateContext();
        var service = Service(context);

        var resultado = await service.RegistarAsync(Pedido((decimal)quantidade));
        var consultado = await service.ObterAsync(resultado.OperacaoStockId);

        await VerificarAsync((decimal)quantidade, 2, 1);
        Assert.True(resultado.OperacaoStockId > 0);
        Assert.Equal(resultado, consultado);
        Assert.Equal("Contagem física", consultado.Justificacao);
        Assert.Equal(TipoOperacaoStock.Ajuste, consultado.Tipo);
        Assert.Equal(_operadorId, consultado.UtilizadorId);
        Assert.Equal(Agora, consultado.Data);
        Assert.Equal(TimeSpan.Zero, consultado.Data.Offset);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    [InlineData(1.0001)]
    public async Task AjusteInvalido_FazRollbackSemIncrementarVersao(double quantidade)
    {
        await using var context = fixture.CreateContext();

        await Assert.ThrowsAsync<PedidoInvalidoException>(() => Service(context).RegistarAsync(Pedido((decimal)quantidade)));

        await VerificarAsync(10, 1, 0);
    }

    [Fact]
    public async Task ExistenciaInexistente_NaoCriaStockNemMovimento()
    {
        await using var context = fixture.CreateContext();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => Service(context).RegistarAsync(Pedido() with { LocalizacaoId = 9999 }));

        await VerificarAsync(10, 1, 0);
        Assert.Equal(1, await context.StocksLocalizacao.CountAsync());
    }

    [Fact]
    public async Task FalhaAoGravarMovimento_ReverteQuantidadeEVersao()
    {
        await using var context = fixture.CreateContext();

        await Assert.ThrowsAsync<DbUpdateException>(() => Service(context, 9999).RegistarAsync(Pedido()));

        await VerificarAsync(10, 1, 0);
        Assert.Empty(context.ChangeTracker.Entries());
        await Service(context).RegistarAsync(Pedido());
        await VerificarAsync(8.125m, 2, 1);
    }

    [Fact]
    public async Task DuasContagensConcorrentes_ApenasUmaEGravada()
    {
        await using var contextoA = fixture.CreateContext();
        await using var contextoB = fixture.CreateContext();
        async Task<Exception?> Executar(AjusteInventarioService service, decimal quantidade)
        {
            try { await service.RegistarAsync(Pedido(quantidade)); return null; }
            catch (Exception ex) { return ex; }
        }

        var resultados = await Task.WhenAll(Executar(Service(contextoA), 8), Executar(Service(contextoB), 12));

        Assert.Single(resultados, resultado => resultado is null);
        Assert.Single(resultados, resultado => resultado is ConflitoException);
        await using var verificacao = fixture.CreateContext();
        var stock = await verificacao.StocksLocalizacao.SingleAsync();
        Assert.Contains(stock.Quantidade, new[] { 8m, 12m });
        Assert.Equal(2, stock.Versao);
        var movimento = await verificacao.Set<OperacaoStock>().SingleAsync();
        Assert.Equal(stock.Quantidade, movimento.QuantidadeResultante);
    }

    [Fact]
    public async Task QuantidadeMudouEVoltouAoValorInicial_VersaoAntigaContinuaEmConflito()
    {
        await using var context = fixture.CreateContext();
        var service = Service(context);
        await service.RegistarAsync(Pedido(8, 1));
        await service.RegistarAsync(Pedido(10, 2));

        await Assert.ThrowsAsync<ConflitoException>(() => service.RegistarAsync(Pedido(10, 1)));

        await VerificarAsync(10, 3, 2);
    }

    [Fact]
    public async Task EntidadeJaEmTracking_LeAVersaoAtualDepoisDoBloqueio()
    {
        await using var antigo = fixture.CreateContext();
        await antigo.StocksLocalizacao.SingleAsync();
        await using (var novo = fixture.CreateContext())
            await Service(novo).RegistarAsync(Pedido(8, 1));

        await Assert.ThrowsAsync<ConflitoException>(() => Service(antigo).RegistarAsync(Pedido(7, 1)));

        await VerificarAsync(8, 2, 1);
    }

    [Fact]
    public async Task Consulta_DeOutroOperador_NaoExpoeOMovimento()
    {
        await using var context = fixture.CreateContext();
        var resultado = await Service(context).RegistarAsync(Pedido());

        await Assert.ThrowsAsync<KeyNotFoundException>(() => Service(context, _outroOperadorId).ObterAsync(resultado.OperacaoStockId));
    }

    [Fact]
    public async Task CancelamentoAntesDoCommit_ReverteStockEMovimentoJaGravados()
    {
        await using var context = fixture.CreateContext();
        var repo = new InventarioRepository(context);
        using var cts = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repo.ExecutarEmTransacaoAsync(async () =>
        {
            var stock = await repo.ObterStockComBloqueioAsync(_localId, _loteId, cts.Token);
            var lote = await repo.ObterLoteAsync(_loteId);
            var artigo = await repo.ObterArtigoAsync(lote!.ArtigoId);
            repo.AdicionarMovimento(stock!.Ajustar(8, "Contagem", lote, artigo!, _operadorId, Agora));
            await repo.GuardarAsync();
            cts.Cancel();
            return true;
        }, cts.Token));

        await VerificarAsync(10, 1, 0);
    }

    private sealed class OperadorFixo(long id) : IOperadorEntradaAtual
    {
        public long ExigirOperadorMobile() => id;
    }

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
