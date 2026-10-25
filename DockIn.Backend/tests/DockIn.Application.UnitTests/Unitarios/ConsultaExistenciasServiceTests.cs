using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Exceptions;
using DockIn.Application.Interfaces;
using DockIn.Application.Interfaces.Auth;
using DockIn.Application.Models.Consultas;
using DockIn.Application.Service;
using DockIn.Domain.Exceptions;
using Moq;

namespace DockIn.Application.UnitTests.Unitarios;

public class ConsultaExistenciasServiceTests
{
    private static Mock<IConsultaExistenciasRepository> Dados()
    {
        var repo = new Mock<IConsultaExistenciasRepository>(MockBehavior.Strict);
        repo.Setup(r => r.ObterLocalizacaoAsync(It.IsAny<long>()))
            .ReturnsAsync((IdentificacaoConsultaDto?)null);
        repo.Setup(r => r.ObterLocalizacaoAsync(1))
            .ReturnsAsync(new IdentificacaoConsultaDto(1, 10, "A", "Zona", true));
        repo.Setup(r => r.ObterLocalizacaoAsync(2))
            .ReturnsAsync(new IdentificacaoConsultaDto(2, 10, "B", "Rack", false));
        repo.Setup(r => r.ObterLocalizacaoAsync(3))
            .ReturnsAsync(new IdentificacaoConsultaDto(3, 10, "C", "Piso", true));
        repo.Setup(r => r.ObterLocalizacaoAsync(4))
            .ReturnsAsync(new IdentificacaoConsultaDto(4, 20, "D", "Zona", true));
        repo.Setup(r => r.ObterExistenciasAsync(It.IsAny<long>()))
            .ReturnsAsync(Array.Empty<ExistenciaConsulta>());
        repo.Setup(r => r.ObterAdjacentesAsync(1, 10)).ReturnsAsync(new long[] { 2 });
        repo.Setup(r => r.ObterAdjacentesAsync(2, 10)).ReturnsAsync(new long[] { 1, 3 });
        repo.Setup(r => r.ObterAdjacentesAsync(4, 20)).ReturnsAsync(Array.Empty<long>());
        return repo;
    }

    private static void DefinirExistencias(Mock<IConsultaExistenciasRepository> repo,
        params ExistenciaConsulta[] existencias)
    {
        repo.Setup(r => r.ObterExistenciasAsync(It.IsAny<long>()))
            .ReturnsAsync((long id) => (IReadOnlyList<ExistenciaConsulta>)existencias
                .Where(e => e.LocalizacaoId == id).ToArray());
    }

    private static ConsultaExistenciasService Servico(Mock<IConsultaExistenciasRepository> repo)
    {
        var relogio = new Mock<TimeProvider>(MockBehavior.Strict);
        relogio.Setup(r => r.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero));
        return new(repo.Object, AutorizacaoPermitida(), relogio.Object);
    }

    private static IAutorizacao AutorizacaoPermitida()
    {
        var autorizacao = new Mock<IAutorizacao>(MockBehavior.Strict);
        autorizacao.Setup(a => a.ExigirConsultaExistencias());
        return autorizacao.Object;
    }
    private static ExistenciaConsulta Linha(long stock, long local, long artigo, long lote, decimal quantidade, string unidade, DateOnly? validade = null, bool ativo = true) => new(stock, local, artigo, "Artigo " + artigo, ativo, lote, "Lote " + lote, validade, quantidade, unidade, 0);

    [Fact]
    public async Task LocalizacaoSemRegistosNaoTemStock()
    {
        var resultado = await Servico(Dados()).ConsultarAsync(1);
        Assert.False(resultado.TemStock);
        Assert.False(resultado.TemRegistos);
        Assert.Empty(resultado.Existencias);
    }

    [Fact]
    public async Task QuantidadeZeroMantemRegistoMasNaoTemStock()
    {
        var repo = Dados();
        DefinirExistencias(repo, Linha(1, 1, 100, 200, 0, "Unidade"));
        var resultado = await Servico(repo).ConsultarAsync(1);
        Assert.False(resultado.TemStock);
        Assert.True(resultado.TemRegistos);
        Assert.Equal(0m, Assert.Single(resultado.Existencias).Quantidade);
    }

    [Fact]
    public async Task ArtigosELotesDistintosNaoMisturamUnidadesOuQuantidades()
    {
        var repo = Dados();
        DefinirExistencias(repo, new[]
        {
            Linha(1, 1, 100, 200, 3, "Unidade"),
            Linha(2, 1, 100, 201, 5, "Unidade"),
            Linha(3, 1, 101, 202, 1.250m, "Quilograma")
        });
        var resultado = await Servico(repo).ConsultarAsync(1);
        Assert.True(resultado.TemStock);
        Assert.Equal(3, resultado.Existencias.Count);
        Assert.Equal(200L, resultado.Existencias[0].LoteId);
        Assert.Equal(201L, resultado.Existencias[1].LoteId);
        Assert.Equal(100L, resultado.Existencias[0].ArtigoId);
        Assert.Equal(101L, resultado.Existencias[2].ArtigoId);
        Assert.Equal("Unidade", resultado.Existencias[0].Unidade);
        Assert.Equal("Quilograma", resultado.Existencias[2].Unidade);
        Assert.Equal(1.250m, resultado.Existencias[2].Quantidade);
    }

    [Fact]
    public async Task AdjacenciasSaoDiretasESemRecursao()
    {
        var resultado = await Servico(Dados()).ConsultarAdjacentesAsync(1);
        Assert.Equal(2L, Assert.Single(resultado.Adjacentes).LocalizacaoId);
        Assert.DoesNotContain(resultado.Adjacentes, l => l.LocalizacaoId == 3);
    }

    [Fact]
    public async Task LigacaoEConsultavelNosDoisSentidos()
    {
        var repo = Dados();
        var resultado = await Servico(repo).ConsultarAdjacentesAsync(2);
        Assert.Equal(new long[] { 1, 3 }, resultado.Adjacentes.Select(l => l.LocalizacaoId).ToArray());
    }

    [Fact]
    public async Task LocalizacaoInativaEArtigoInativoContinuamVisiveis()
    {
        var repo = Dados();
        DefinirExistencias(repo, Linha(1, 2, 100, 200, 2, "Unidade", ativo: false));
        var resultado = await Servico(repo).ConsultarAdjacentesAsync(1);
        var local = Assert.Single(resultado.Adjacentes);
        Assert.False(local.Ativa);
        Assert.True(local.TemStock);
        Assert.False(Assert.Single(local.Existencias).ArtigoAtivo);
        Assert.False((await Servico(repo).ConsultarAsync(2)).Ativa);
    }

    [Fact]
    public async Task ValidadePassadaHojeENulaSemApagarExistencias()
    {
        var repo = Dados();
        DefinirExistencias(repo, new[]
        {
            Linha(1, 1, 100, 200, 2, "Unidade", new DateOnly(2026, 10, 14)),
            Linha(2, 1, 100, 201, 2, "Unidade", new DateOnly(2026, 10, 15)),
            Linha(3, 1, 100, 202, 2, "Unidade")
        });
        var resultado = await Servico(repo).ConsultarAsync(1);
        Assert.True(resultado.Existencias[0].Expirado);
        Assert.False(resultado.Existencias[1].Expirado);
        Assert.False(resultado.Existencias[2].Expirado);
        Assert.Equal(3, resultado.Existencias.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task IdentificadorInvalidoTemExcecaoPropria(long id) => await Assert.ThrowsAsync<ConsultaExistenciasInvalidaException>(() => Servico(Dados()).ConsultarAsync(id));
    [Fact]
    public async Task LocalizacaoInexistenteTemExcecaoPropria() => await Assert.ThrowsAsync<LocalizacaoConsultaNaoEncontradaException>(() => Servico(Dados()).ConsultarAsync(99));
    [Fact]
    public async Task SemLigacoesDevolveListaVazia() => Assert.Empty((await Servico(Dados()).ConsultarAdjacentesAsync(4)).Adjacentes);
    [Fact]
    public async Task AdjacenciaDeOutroArmazemRecusada()
    {
        var repo = Dados();
        repo.Setup(r => r.ObterAdjacentesAsync(1, 10)).ReturnsAsync(new long[] { 4 });
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAdjacentesAsync(1));
    }

    [Fact]
    public async Task NaoDuplicaAdjacencias()
    {
        var repo = Dados();
        repo.Setup(r => r.ObterAdjacentesAsync(1, 10)).ReturnsAsync(new long[] { 2, 2 });
        Assert.Single((await Servico(repo).ConsultarAdjacentesAsync(1)).Adjacentes);
    }

    [Fact]
    public async Task ConsultarUsaApenasOperacoesDeLeitura()
    {
        var repo = Dados();
        var linha = Linha(1, 2, 100, 200, 2, "Unidade");
        DefinirExistencias(repo, linha);
        var service = Servico(repo);

        await service.ConsultarAsync(2);
        await service.ConsultarAdjacentesAsync(1);

        repo.Verify(r => r.ObterLocalizacaoAsync(1), Times.Once);
        repo.Verify(r => r.ObterLocalizacaoAsync(2), Times.Exactly(2));
        repo.Verify(r => r.ObterExistenciasAsync(2), Times.Exactly(2));
        repo.Verify(r => r.ObterAdjacentesAsync(1, 10), Times.Once);
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QuantidadeNegativaRecusada()
    {
        var repo = Dados();
        DefinirExistencias(repo, Linha(1, 1, 100, 200, -1m, "Unidade"));
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }

    [Fact]
    public async Task RegistoDuplicadoRecusado()
    {
        var repo = Dados();
        var linha = Linha(1, 1, 100, 200, 1m, "Unidade");
        DefinirExistencias(repo, new[]
        {
            linha,
            linha
        });
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }

    [Fact]
    public async Task MesmoArtigoComUnidadesDiferentesRecusado()
    {
        var repo = Dados();
        DefinirExistencias(repo, new[]
        {
            Linha(1, 1, 100, 200, 1m, "Unidade"),
            Linha(2, 1, 100, 201, 1m, "Quilograma")
        });
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task AdjacenciaInvalidaRecusada(long id)
    {
        var repo = Dados();
        repo.Setup(r => r.ObterAdjacentesAsync(1, 10)).ReturnsAsync(new[] { id });
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAdjacentesAsync(1));
    }

    [Theory]
    [InlineData("Unidade", "1.5")]
    [InlineData("Caixa", "0.001")]
    [InlineData("Quilograma", "1.0001")]
    [InlineData("Litro", "0.0001")]
    [InlineData("Desconhecida", "1")]
    public async Task PrecisaoOuUnidadeInvalidaNaoEArredondada(string unidade, string quantidade)
    {
        var repo = Dados();
        DefinirExistencias(repo, Linha(1, 1, 100, 200, decimal.Parse(quantidade, System.Globalization.CultureInfo.InvariantCulture), unidade));
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }
}
