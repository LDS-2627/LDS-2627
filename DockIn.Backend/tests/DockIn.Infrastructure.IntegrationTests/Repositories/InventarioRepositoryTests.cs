using DockIn.Application.Exceptions;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class InventarioRepositoryTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Agora = new(2026, 10, 24, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Hoje = new(2026, 10, 24);

    private readonly PostgreSqlFixture _fixture = fixture;

    private long _artigoId;
    private long _armazemId;
    private long _loteId;
    private long _utilizadorId;
    private long _origemId;
    private long _destinoId;

    public async Task InitializeAsync()
    {
        await _fixture.LimparAsync();
        await CriarDadosAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    // Cria um armazém com duas localizações e um lote com 100 unidades na primeira (versão 1).
    private async Task CriarDadosAsync()
    {
        await using var context = _fixture.CreateContext();

        var armazem = Armazem.Criar("Central", null);
        var artigo = Artigo.Criar("Parafuso", null, UnidadeMedida.Unidade, false, 0m);
        var utilizador = Utilizador.Criar("Operador", "operador@dockin.local", "hash", Perfil.Operador);

        context.AddRange(armazem, artigo, utilizador);

        await context.SaveChangesAsync();

        var origem = Localizacao.Criar(armazem.Id, "A-01", "Prateleira");
        var destino = Localizacao.Criar(armazem.Id, "A-02", "Prateleira");
        var lote = Lote.Criar(artigo, armazem, "L-001", null, Hoje);

        context.AddRange(origem, destino, lote);

        await context.SaveChangesAsync();

        var stock = StockLocalizacao.CriarVazio(origem, lote);
        context.Add(stock);
        await context.SaveChangesAsync();

        stock.RegistarEntrada(100m, lote, artigo, utilizador.Id, Agora);
        await context.SaveChangesAsync();

        _armazemId = armazem.Id;
        _artigoId = artigo.Id;
        _loteId = lote.Id;
        _utilizadorId = utilizador.Id;
        _origemId = origem.Id;
        _destinoId = destino.Id;
    }

    private async Task<(StockLocalizacao Stock, Lote Lote, Artigo Artigo)> CarregarOrigemAsync(
        InventarioRepository repositorio)
    {
        var lote = await repositorio.ObterLoteAsync(_loteId);
        var artigo = await repositorio.ObterArtigoAsync(_artigoId);
        var localizacao = await repositorio.ObterLocalizacaoAsync(_origemId);
        var stock = await repositorio.ObterStockAsync(localizacao!, lote!);

        return (stock!, lote!, artigo!);
    }

    [Trait("TestCase", "TC-IT-STK-47009")]
    [Fact]
    public async Task GuardarAsync_ComSaida_PersisteExistenciaEMovimentoJuntos()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);

        var movimento = stock.RegistarSaida(30m, lote, artigo, _utilizadorId, Agora);
        repositorio.AdicionarMovimento(movimento);
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var guardado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);
        var registo = await verificacao.Set<OperacaoStock>()
            .AsNoTracking()
            .SingleAsync();

        (movimento.Id > 0).Should().BeTrue();
        guardado.Quantidade.Should().Be(70m);
        guardado.Versao.Should().Be(2);
        registo.StockLocalizacaoId.Should().Be(guardado.Id);
        registo.UtilizadorId.Should().Be(_utilizadorId);
        registo.Tipo.Should().Be(TipoOperacaoStock.Saida);
        registo.QuantidadeResultante.Should().Be(70m);
        registo.Data.Should().Be(Agora);
    }

    [Trait("TestCase", "TC-IT-STK-47008")]
    [Fact]
    public async Task GuardarAsync_ComMovimentoDeSaida_GravaTipoComoTexto()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);

        repositorio.AdicionarMovimento(stock.RegistarSaida(10m, lote, artigo, _utilizadorId, Agora));
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var tipo = await verificacao.Database
            .SqlQueryRaw<string>("SELECT tipo AS \"Value\" FROM public.operacao_stock")
            .SingleAsync();

        tipo.Should().Be("Saida");
    }

    [Trait("TestCase", "TC-IT-STK-47007")]
    [Fact]
    public async Task GuardarAsync_FalhaNoMovimento_NaoAlteraAExistencia()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);

        // O utilizador 9999 não existe: a gravação do movimento falha por violar a chave estrangeira.
        repositorio.AdicionarMovimento(stock.RegistarSaida(30m, lote, artigo, 9999, Agora));

        await FluentActions.Awaiting(() => repositorio.GuardarAsync()).Should().ThrowExactlyAsync<DbUpdateException>();

        await using var verificacao = _fixture.CreateContext();
        var guardado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);

        guardado.Quantidade.Should().Be(100m);
        guardado.Versao.Should().Be(1);
        (await verificacao.Set<OperacaoStock>()
            .ToListAsync()).Should().BeEmpty();
    }

    [Trait("TestCase", "TC-IT-STK-47006")]
    [Fact]
    public async Task GuardarAsync_DuasSaidasSobreAMesmaVersao_AsegundaDaConflito()
    {
        await using var contextoA = _fixture.CreateContext();
        await using var contextoB = _fixture.CreateContext();
        var repositorioA = new InventarioRepository(contextoA);
        var repositorioB = new InventarioRepository(contextoB);
        var (stockA, loteA, artigoA) = await CarregarOrigemAsync(repositorioA);
        var (stockB, loteB, artigoB) = await CarregarOrigemAsync(repositorioB);

        repositorioA.AdicionarMovimento(stockA.RegistarSaida(60m, loteA, artigoA, _utilizadorId, Agora));
        await repositorioA.GuardarAsync();

        repositorioB.AdicionarMovimento(stockB.RegistarSaida(60m, loteB, artigoB, _utilizadorId, Agora));
        await FluentActions.Awaiting(() => repositorioB.GuardarAsync()).Should().ThrowExactlyAsync<VersaoStockDivergenteException>();

        await using var verificacao = _fixture.CreateContext();
        var guardado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);

        guardado.Quantidade.Should().Be(40m);
        (await verificacao.Set<OperacaoStock>()
            .ToListAsync()).Should().ContainSingle();
    }

    [Trait("TestCase", "TC-IT-STK-47005")]
    [Fact]
    public async Task GarantirStockComQuantidadeZeroAsync_ComExistenciaPresenteOuAusente_CriaApenasQuandoFalta()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var lote = await repositorio.ObterLoteAsync(_loteId);
        var destino = await repositorio.ObterLocalizacaoAsync(_destinoId);

        var criada = await repositorio.GarantirStockComQuantidadeZeroAsync(destino!, lote!);
        await repositorio.GuardarAsync();
        var existente = await repositorio.GarantirStockComQuantidadeZeroAsync(destino!, lote!);

        await using var verificacao = _fixture.CreateContext();
        var linhas = await verificacao.StocksLocalizacao.AsNoTracking()
            .Where(s => s.LocalizacaoId == _destinoId && s.LoteId == _loteId)
            .ToListAsync();

        criada.Quantidade.Should().Be(0m);
        existente.Should().BeSameAs(criada);
        linhas.Should().ContainSingle();
    }

    [Trait("TestCase", "TC-IT-STK-47004")]
    [Fact]
    public async Task GuardarAsync_ComAlocacao_GravaOrigemEDestinoComVersoesAtualizadas()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (origem, lote, artigo) = await CarregarOrigemAsync(repositorio);
        var localizacaoDestino = await repositorio.ObterLocalizacaoAsync(_destinoId);
        var destino = await repositorio.GarantirStockComQuantidadeZeroAsync(localizacaoDestino!, lote);

        origem.AlocarPara(destino, 40m, lote, artigo);
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var origemGravada = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);
        var destinoGravado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _destinoId && s.LoteId == _loteId);

        origemGravada.Quantidade.Should().Be(60m);
        origemGravada.Versao.Should().Be(2);
        destinoGravado.Quantidade.Should().Be(40m);
        destinoGravado.Versao.Should().Be(1);
        (await verificacao.Set<OperacaoStock>()
            .ToListAsync()).Should().BeEmpty();
    }

    [Trait("TestCase", "TC-IT-STK-47003")]
    [Fact]
    public async Task GuardarAsync_EntradaComLoteNovo_GravaLoteExistenciaEMovimentoJuntos()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var artigo = await repositorio.ObterArtigoAsync(_artigoId);
        var armazem = await repositorio.ObterArmazemAsync(_armazemId);
        var destino = await repositorio.ObterLocalizacaoAsync(_destinoId);

        // Nada disto tem Id antes de gravar: as navegações é que ligam o lote, a existência e o movimento.
        var lote = Lote.Criar(artigo!, armazem!, "L-NOVO", null, Hoje);
        repositorio.AdicionarLote(lote);
        var stock = await repositorio.GarantirStockComQuantidadeZeroAsync(destino!, lote);
        var movimento = stock.RegistarEntrada(25m, lote, artigo!, _utilizadorId, Agora);
        repositorio.AdicionarMovimento(movimento);
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var loteGravado = await verificacao.Lotes.AsNoTracking()
            .SingleAsync(l => l.Referencia == "L-NOVO");
        var stockGravado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LoteId == loteGravado.Id);
        var registo = await verificacao.Set<OperacaoStock>()
            .AsNoTracking()
            .SingleAsync();

        stockGravado.LocalizacaoId.Should().Be(_destinoId);
        stockGravado.Quantidade.Should().Be(25m);
        stockGravado.Versao.Should().Be(1);
        registo.StockLocalizacaoId.Should().Be(stockGravado.Id);
        registo.Tipo.Should().Be(TipoOperacaoStock.Entrada);
        registo.QuantidadeResultante.Should().Be(25m);
    }

    [Trait("TestCase", "TC-IT-STK-47002")]
    [Fact]
    public async Task GuardarAsync_ReferenciaDeLoteRepetida_DaConflito()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var artigo = await repositorio.ObterArtigoAsync(_artigoId);
        var armazem = await repositorio.ObterArmazemAsync(_armazemId);

        // "L-001" já existe neste artigo, criado em CriarDadosAsync.
        repositorio.AdicionarLote(Lote.Criar(artigo!, armazem!, "L-001", null, Hoje));

        var erro = (await FluentActions.Awaiting(() => repositorio.GuardarAsync()).Should().ThrowExactlyAsync<ConflitoException>()).Which;

        erro.Message.Should().Be("Referência já existente neste artigo; utilize loteId.");
    }

    [Trait("TestCase", "TC-IT-STK-47001")]
    [Fact]
    public async Task ObterMovimentoAsync_ComAutorOuOutroUtilizador_DevolveApenasAoAutor()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);
        var movimento = stock.RegistarSaida(10m, lote, artigo, _utilizadorId, Agora);
        repositorio.AdicionarMovimento(movimento);
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var consulta = new InventarioRepository(verificacao);

        (await consulta.ObterMovimentoAsync(movimento.Id, _utilizadorId)).Should().NotBeNull();
        (await consulta.ObterMovimentoAsync(movimento.Id, _utilizadorId + 1)).Should().BeNull();
    }
}
