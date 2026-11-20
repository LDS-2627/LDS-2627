using DockIn.Application.DTOs.Existencias;
using DockIn.Application.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Persistence;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class ConsultaInventarioTests(ConsultaExistenciasFixture fixture)
    : IClassFixture<ConsultaExistenciasFixture>, IAsyncLifetime
{
    private const long ArmazemNorte = 10;
    private const long ArmazemSul = 20;

    private const long LocalizacaoA = 101;
    private const long LocalizacaoB = 102;
    private const long LocalizacaoC = 103;
    private const long LocalizacaoD = 104;
    private const long LocalizacaoInexistente = 999;

    private const long LoteSemValidade = 200;
    private const long LoteComValidade = 202;

    private static readonly DateOnly Hoje = new(2026, 10, 15);

    private ApplicationDbContext _context = null!;
    private ConsultaInventario _consulta = null!;

    public Task InitializeAsync()
    {
        _context = fixture.CreateContext();
        _consulta = new ConsultaInventario(_context);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _context.DisposeAsync();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-001")]
    [Trait("Area", "STK")]
    public async Task ObterLocalizacaoAsync_LocalizacaoInativa_DevolveIdentificacaoComAtivaFalse()
    {
        // Arrange (B está inativa)

        // Act
        IdentificacaoConsultaDTO? localizacao = (await _consulta.ObterLocalizacaoAsync(LocalizacaoB))!;

        // Assert
        localizacao.Should().NotBeNull();
        ((localizacao.LocalizacaoId, localizacao.ArmazemId, localizacao.Codigo, localizacao.Tipo,
                localizacao.Ativa)).Should().Be((LocalizacaoB, ArmazemNorte, "B", "Rack", false));
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-002")]
    [Trait("Area", "STK")]
    public async Task ObterLocalizacaoAsync_LocalizacaoInexistente_DevolveNull()
    {
        // Arrange (999 não existe)

        // Act
        IdentificacaoConsultaDTO? localizacao = await _consulta.ObterLocalizacaoAsync(LocalizacaoInexistente);

        // Assert
        localizacao.Should().BeNull();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-003")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_VariosArtigosELotes_DevolveLinhasOrdenadasPorArtigoELote()
    {
        // Arrange (A tem três lotes de dois artigos com unidades diferentes)

        // Act
        IReadOnlyList<ExistenciaResultado> existencias = await _consulta.ObterExistenciasAsync(LocalizacaoA, Hoje);

        // Assert
        existencias.Should().SatisfyRespectively(linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade, linha.ArtigoAtivo).Should().Be((100L, 200L, 3m, "Unidade", true)),
            linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade, linha.ArtigoAtivo).Should().Be((100L, 201L, 5m, "Unidade", true)),
            linha => (linha.ArtigoId, linha.LoteId, linha.Quantidade, linha.Unidade, linha.ArtigoAtivo).Should().Be((101L, 202L, 1.250m, "Quilograma", false)));
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-004")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_VersaoAcimaDe2Elevado53_PreservaOValorExato()
    {
        // Arrange (a versão 9007199254740993 = 2^53 + 1 não cabe num double sem perder precisão)

        // Act
        IReadOnlyList<ExistenciaResultado> existencias = await _consulta.ObterExistenciasAsync(LocalizacaoA, Hoje);

        // Assert
        (existencias.Single(e => e.LoteId == LoteSemValidade).Versao).Should().Be(9007199254740993L);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-005")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_QuantidadeZero_DevolveORegisto()
    {
        // Arrange (B tem o lote 200 com quantidade 0)

        // Act
        IReadOnlyList<ExistenciaResultado> existencias = await _consulta.ObterExistenciasAsync(LocalizacaoB, Hoje);

        // Assert
        existencias.Should().ContainSingle().Which.Quantidade.Should().Be(0m);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-006")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_LocalizacaoSemRegistos_DevolveListaVazia()
    {
        // Arrange (D nunca teve stock)

        // Act
        IReadOnlyList<ExistenciaResultado> existencias = await _consulta.ObterExistenciasAsync(LocalizacaoD, Hoje);

        // Assert
        existencias.Should().BeEmpty();
    }

    [Theory]
    [Trait("TestCase", "TC-IT-STK-007")]
    [Trait("Area", "STK")]
    [InlineData("2026-10-13", false)]  // véspera da validade
    [InlineData("2026-10-14", false)]  // expira hoje: ainda não está expirado
    [InlineData("2026-10-15", true)]   // dia seguinte à validade
    public async Task ObterExistenciasAsync_ValidadeFaceAHoje_CalculaExpirado(string hoje, bool expiradoEsperado)
    {
        // Arrange (lote 202 com validade 2026-10-14)
        DateOnly dataReferencia = DateOnly.Parse(hoje);

        // Act
        IReadOnlyList<ExistenciaResultado> existencias =
            await _consulta.ObterExistenciasAsync(LocalizacaoA, dataReferencia);

        // Assert
        (existencias.Single(e => e.LoteId == LoteComValidade).Expirado).Should().Be(expiradoEsperado);
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-008")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_LoteSemValidade_NuncaEstaExpirado()
    {
        // Arrange (data de referência muito no futuro)
        var muitoDepois = new DateOnly(2100, 1, 1);

        // Act
        IReadOnlyList<ExistenciaResultado> existencias = await _consulta.ObterExistenciasAsync(LocalizacaoA, muitoDepois);

        // Assert
        (existencias.Single(e => e.LoteId == LoteSemValidade).Expirado).Should().BeFalse();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-009")]
    [Trait("Area", "STK")]
    public async Task ObterExistenciasAsync_ConsultaDeLeitura_NaoDeixaEntidadesNoChangeTracker()
    {
        // Arrange (contexto novo, sem entidades seguidas)

        // Act
        await _consulta.ObterExistenciasAsync(LocalizacaoA, Hoje);

        // Assert
        _context.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-010")]
    [Trait("Area", "STK")]
    public async Task ObterAdjacentesAsync_ExtremoDeUmaLigacao_DevolveSoAAdjacenteDireta()
    {
        // Arrange (A–B–C: C só é alcançável através de B)

        // Act
        IReadOnlyList<long> adjacentes = await _consulta.ObterAdjacentesAsync(LocalizacaoA, ArmazemNorte);

        // Assert
        adjacentes.Should().Equal(new[] { LocalizacaoB });
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-011")]
    [Trait("Area", "STK")]
    public async Task ObterAdjacentesAsync_LocalizacaoNoMeio_DevolveAmbosOsSentidosOrdenados()
    {
        // Arrange (B é o extremo B de A–B e o extremo A de B–C)

        // Act
        IReadOnlyList<long> adjacentes = await _consulta.ObterAdjacentesAsync(LocalizacaoB, ArmazemNorte);

        // Assert
        adjacentes.Should().Equal(new[] { LocalizacaoA, LocalizacaoC });
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-012")]
    [Trait("Area", "STK")]
    public async Task ObterAdjacentesAsync_ArmazemDiferenteDoDaLocalizacao_DevolveListaVazia()
    {
        // Arrange (A pertence ao armazém 10)

        // Act
        IReadOnlyList<long> adjacentes = await _consulta.ObterAdjacentesAsync(LocalizacaoA, ArmazemSul);

        // Assert
        adjacentes.Should().BeEmpty();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-STK-013")]
    [Trait("Area", "STK")]
    public async Task ObterAdjacentesAsync_SemLigacoes_DevolveListaVazia()
    {
        // Arrange (D não tem ligações)

        // Act
        IReadOnlyList<long> adjacentes = await _consulta.ObterAdjacentesAsync(LocalizacaoD, ArmazemNorte);

        // Assert
        adjacentes.Should().BeEmpty();
    }
}
