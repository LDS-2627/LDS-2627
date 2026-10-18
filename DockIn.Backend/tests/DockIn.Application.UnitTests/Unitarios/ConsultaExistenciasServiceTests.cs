using DockIn.Application.Interfaces;
using Moq;
using DockIn.Application.Dtos.Existencias;
using DockIn.Application.Services;
using DockIn.Application.Models.Consultas;
using DockIn.Application.UnitTests.Apoio;
using DockIn.Domain.Exceptions;

namespace DockIn.Application.UnitTests.Unitarios;

public class ConsultaExistenciasServiceTests
{
    private static ConsultaExistenciasRepositoryFake Dados()
    {
        var repo = new ConsultaExistenciasRepositoryFake();
        repo.Localizacoes.AddRange(new[]
        {
            new IdentificacaoConsultaDto(1, 10, "A", "Zona", true),
            new IdentificacaoConsultaDto(2, 10, "B", "Rack", false),
            new IdentificacaoConsultaDto(3, 10, "C", "Piso", true),
            new IdentificacaoConsultaDto(4, 20, "D", "Zona", true)
        });
        repo.Ligacoes.AddRange(new[]
        {
            (10L, 1L, 2L),
            (10L, 2L, 3L)
        });
        return repo;
    }

    private static ConsultaExistenciasService Servico(ConsultaExistenciasRepositoryFake repo) => new(repo, AutorizacaoPermitida(), new RelogioConsultaFake());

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
        repo.Existencias.Add(Linha(1, 1, 100, 200, 0, "Unidade"));
        var resultado = await Servico(repo).ConsultarAsync(1);
        Assert.False(resultado.TemStock);
        Assert.True(resultado.TemRegistos);
        Assert.Equal(0m, Assert.Single(resultado.Existencias).Quantidade);
    }

    [Fact]
    public async Task ArtigosELotesDistintosNaoMisturamUnidadesOuQuantidades()
    {
        var repo = Dados();
        repo.Existencias.AddRange(new[]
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
        repo.Existencias.Add(Linha(1, 2, 100, 200, 2, "Unidade", ativo: false));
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
        repo.Existencias.AddRange(new[]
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
        repo.AdjacenciasForcadas = new long[] { 4 };
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAdjacentesAsync(1));
    }

    [Fact]
    public async Task NaoDuplicaAdjacencias()
    {
        var repo = Dados();
        repo.AdjacenciasForcadas = new long[] { 2, 2 };
        Assert.Single((await Servico(repo).ConsultarAdjacentesAsync(1)).Adjacentes);
    }

    [Fact]
    public async Task ConsultarNaoAlteraDadosOuLigacoes()
    {
        var repo = Dados();
        repo.Existencias.Add(Linha(1, 2, 100, 200, 2, "Unidade"));
        var antes = repo.Existencias.ToArray();
        var locais = repo.Localizacoes.ToArray();
        var ligacoes = repo.Ligacoes.ToArray();
        await Servico(repo).ConsultarAsync(2);
        await Servico(repo).ConsultarAdjacentesAsync(1);
        Assert.Equal(antes, repo.Existencias.ToArray());
        Assert.Equal(locais, repo.Localizacoes.ToArray());
        Assert.Equal(ligacoes, repo.Ligacoes.ToArray());
    }

    [Fact]
    public async Task QuantidadeNegativaRecusada()
    {
        var repo = Dados();
        repo.Existencias.Add(Linha(1, 1, 100, 200, -1m, "Unidade"));
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }

    [Fact]
    public async Task RegistoDuplicadoRecusado()
    {
        var repo = Dados();
        var linha = Linha(1, 1, 100, 200, 1m, "Unidade");
        repo.Existencias.AddRange(new[]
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
        repo.Existencias.AddRange(new[]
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
        repo.AdjacenciasForcadas = new[]
        {
            id
        };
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
        repo.Existencias.Add(Linha(1, 1, 100, 200, decimal.Parse(quantidade, System.Globalization.CultureInfo.InvariantCulture), unidade));
        await Assert.ThrowsAsync<DadosConsultaInconsistentesException>(() => Servico(repo).ConsultarAsync(1));
    }
}
