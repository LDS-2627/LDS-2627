using DockIn.Application.Exceptions;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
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

    [Fact]
    public async Task GuardarAsync_SaidaGravaAExistenciaEOMovimentoJuntos()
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

        Assert.True(movimento.Id > 0);
        Assert.Equal(70m, guardado.Quantidade);
        Assert.Equal(2, guardado.Versao);
        Assert.Equal(guardado.Id, registo.StockLocalizacaoId);
        Assert.Equal(_utilizadorId, registo.UtilizadorId);
        Assert.Equal(TipoOperacaoStock.Saida, registo.Tipo);
        Assert.Equal(70m, registo.QuantidadeResultante);
        Assert.Equal(Agora, registo.Data);
    }

    [Fact]
    public async Task GuardarAsync_GravaOTipoDoMovimentoComoTexto()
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

        Assert.Equal("Saida", tipo);
    }

    [Fact]
    public async Task GuardarAsync_FalhaNoMovimento_NaoAlteraAExistencia()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);

        // O utilizador 9999 não existe: a gravação do movimento falha por violar a chave estrangeira.
        repositorio.AdicionarMovimento(stock.RegistarSaida(30m, lote, artigo, 9999, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => repositorio.GuardarAsync());

        await using var verificacao = _fixture.CreateContext();
        var guardado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);

        Assert.Equal(100m, guardado.Quantidade);
        Assert.Equal(1, guardado.Versao);
        Assert.Empty(await verificacao.Set<OperacaoStock>()
            .ToListAsync());
    }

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
        await Assert.ThrowsAsync<VersaoStockDivergenteException>(() => repositorioB.GuardarAsync());

        await using var verificacao = _fixture.CreateContext();
        var guardado = await verificacao.StocksLocalizacao.AsNoTracking()
            .SingleAsync(s => s.LocalizacaoId == _origemId && s.LoteId == _loteId);

        Assert.Equal(40m, guardado.Quantidade);
        Assert.Single(await verificacao.Set<OperacaoStock>()
            .ToListAsync());
    }

    [Fact]
    public async Task GarantirStockComQuantidadeZeroAsync_CriaAExistenciaSoQuandoFalta()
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

        Assert.Equal(0m, criada.Quantidade);
        Assert.Same(criada, existente);
        Assert.Single(linhas);
    }

    [Fact]
    public async Task GuardarAsync_AlocacaoGravaOrigemEDestinoComAsVersoesAtualizadas()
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

        Assert.Equal(60m, origemGravada.Quantidade);
        Assert.Equal(2, origemGravada.Versao);
        Assert.Equal(40m, destinoGravado.Quantidade);
        Assert.Equal(1, destinoGravado.Versao);
        Assert.Empty(await verificacao.Set<OperacaoStock>()
            .ToListAsync());
    }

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

        Assert.Equal(_destinoId, stockGravado.LocalizacaoId);
        Assert.Equal(25m, stockGravado.Quantidade);
        Assert.Equal(1, stockGravado.Versao);
        Assert.Equal(stockGravado.Id, registo.StockLocalizacaoId);
        Assert.Equal(TipoOperacaoStock.Entrada, registo.Tipo);
        Assert.Equal(25m, registo.QuantidadeResultante);
    }

    [Fact]
    public async Task GuardarAsync_ReferenciaDeLoteRepetida_DaConflito()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var artigo = await repositorio.ObterArtigoAsync(_artigoId);
        var armazem = await repositorio.ObterArmazemAsync(_armazemId);

        // "L-001" já existe neste artigo, criado em CriarDadosAsync.
        repositorio.AdicionarLote(Lote.Criar(artigo!, armazem!, "L-001", null, Hoje));

        var erro = await Assert.ThrowsAsync<ConflitoException>(() => repositorio.GuardarAsync());

        Assert.Equal("Referência já existente neste artigo; utilize loteId.", erro.Message);
    }

    [Fact]
    public async Task ObterMovimentoAsync_SoDevolveOMovimentoAoSeuAutor()
    {
        await using var context = _fixture.CreateContext();
        var repositorio = new InventarioRepository(context);
        var (stock, lote, artigo) = await CarregarOrigemAsync(repositorio);
        var movimento = stock.RegistarSaida(10m, lote, artigo, _utilizadorId, Agora);
        repositorio.AdicionarMovimento(movimento);
        await repositorio.GuardarAsync();

        await using var verificacao = _fixture.CreateContext();
        var consulta = new InventarioRepository(verificacao);

        Assert.NotNull(await consulta.ObterMovimentoAsync(movimento.Id, _utilizadorId));
        Assert.Null(await consulta.ObterMovimentoAsync(movimento.Id, _utilizadorId + 1));
    }
}