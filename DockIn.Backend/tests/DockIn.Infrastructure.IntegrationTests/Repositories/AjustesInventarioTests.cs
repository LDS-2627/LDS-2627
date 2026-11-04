using DockIn.Application.DTOs;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Interfaces.Stocks;
using DockIn.Application.Service;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Area", "STK")]
[Trait("Issue", "I033")]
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
        var stock = StockLocalizacao.CriarVazio(local, lote);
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
        stock.Quantidade.Should().Be(quantidade);
        stock.Versao.Should().Be(versao);
        (await context.Set<OperacaoStock>().CountAsync()).Should().Be(movimentos);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3301")]
    [InlineData(0)]
    [InlineData(8.125)]
    [InlineData(12.5)]
    public async Task RegistarAsync_InativosELoteExpirado_GravaStockEMovimento(double quantidade)
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var service = Service(context);

        // Act
        var resultado = await service.RegistarAsync(Pedido((decimal)quantidade));
        var consultado = await new InventarioRepository(context).ObterMovimentoAsync(resultado.OperacaoStockId, _operadorId);

        // Assert
        await VerificarAsync((decimal)quantidade, 2, 1);
        resultado.OperacaoStockId.Should().BePositive();
        consultado.Should().NotBeNull();
        consultado!.Id.Should().Be(resultado.OperacaoStockId);
        consultado.Justificacao.Should().Be("Contagem física");
        consultado.Tipo.Should().Be(TipoOperacaoStock.Ajuste);
        consultado.UtilizadorId.Should().Be(_operadorId);
        consultado.Data.Should().Be(Agora);
        consultado.Data.Offset.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-3302")]
    [InlineData(-1)]
    [InlineData(10)]
    [InlineData(1.0001)]
    public async Task RegistarAsync_ContagemInvalida_PreservaSaldoVersaoEHistorico(double quantidade)
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var executar = () => Service(context).RegistarAsync(Pedido((decimal)quantidade));

        // Assert
        await executar.Should().ThrowAsync<PedidoInvalidoException>();

        await VerificarAsync(10, 1, 0);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3303")]
    public async Task RegistarAsync_LocalizacaoInexistente_NaoCriaStockNemMovimento()
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var executar = () => Service(context).RegistarAsync(Pedido() with { LocalizacaoId = 9999 });

        // Assert
        await executar.Should().ThrowAsync<KeyNotFoundException>();

        await VerificarAsync(10, 1, 0);
        (await context.StocksLocalizacao.CountAsync()).Should().Be(1);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3304")]
    public async Task RegistarAsync_FalhaAoGravarMovimento_ReverteQuantidadeEVersao()
    {
        // Arrange
        await using var context = fixture.CreateContext();

        // Act
        var executar = () => Service(context, 9999).RegistarAsync(Pedido());

        // Assert
        await executar.Should().ThrowAsync<DbUpdateException>();

        await VerificarAsync(10, 1, 0);
        await using var novaTentativa = fixture.CreateContext();
        await Service(novaTentativa).RegistarAsync(Pedido());
        await VerificarAsync(8.125m, 2, 1);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3305")]
    public async Task RegistarAsync_DuasContagensConcorrentes_GravaApenasUma()
    {
        // Arrange
        await using var contextoA = fixture.CreateContext();
        await using var contextoB = fixture.CreateContext();
        var serviceA = Service(contextoA);
        var serviceB = Service(contextoB);

        // Act
        var resultados = await Task.WhenAll(
            Record.ExceptionAsync(() => serviceA.RegistarAsync(Pedido(8))),
            Record.ExceptionAsync(() => serviceB.RegistarAsync(Pedido(12))));

        // Assert
        resultados.Should().ContainSingle(resultado => resultado == null);
        resultados.Should().ContainSingle(resultado => resultado is ConflitoException);
        await using var verificacao = fixture.CreateContext();
        var stock = await verificacao.StocksLocalizacao.SingleAsync();
        stock.Quantidade.Should().BeOneOf(8m, 12m);
        stock.Versao.Should().Be(2);
        var movimento = await verificacao.Set<OperacaoStock>().SingleAsync();
        movimento.QuantidadeResultante.Should().Be(stock.Quantidade);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3306")]
    public async Task RegistarAsync_QuantidadeRegressouAoValorInicial_RecusaVersaoAntiga()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var service = Service(context);
        await service.RegistarAsync(Pedido(8, 1));
        await service.RegistarAsync(Pedido(10, 2));

        // Act
        var executar = () => service.RegistarAsync(Pedido(10, 1));

        // Assert
        await executar.Should().ThrowAsync<ConflitoException>();

        await VerificarAsync(10, 3, 2);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3307")]
    public async Task RegistarAsync_EntidadeEmTrackingDesatualizada_DaConflitoAoGuardar()
    {
        // Arrange
        await using var antigo = fixture.CreateContext();
        await antigo.StocksLocalizacao.SingleAsync();
        await using (var novo = fixture.CreateContext())
            await Service(novo).RegistarAsync(Pedido(8, 1));

        // Act
        var executar = () => Service(antigo).RegistarAsync(Pedido(7, 1));

        // Assert
        await executar.Should().ThrowAsync<ConflitoException>();

        await VerificarAsync(8, 2, 1);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-3308")]
    public async Task ObterMovimentoAsync_OutroOperador_NaoExpoeMovimento()
    {
        // Arrange
        await using var context = fixture.CreateContext();
        var resultado = await Service(context).RegistarAsync(Pedido());

        // Act
        var movimento = await new InventarioRepository(context).ObterMovimentoAsync(resultado.OperacaoStockId, _outroOperadorId);

        // Assert
        movimento.Should().BeNull();
    }

    private sealed class OperadorFixo(long id) : IAutorizacao
    {
        public long ExigirLicitador() => throw new NotSupportedException();
        public long ExigirOperadorMobile() => id;
        public long ExigirGestaoLicitacoes() => throw new NotSupportedException();
        public void ExigirGestaoUtilizadores() => throw new NotSupportedException();
        public void ExigirConsultaExistencias() => throw new NotSupportedException();
        public void ExigirPesquisaInventario() => throw new NotSupportedException();
        public void ExigirAlocacaoStock() => throw new NotSupportedException();
    }

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
    }
}
