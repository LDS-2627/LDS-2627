using DockIn.Application.Exceptions;
using DockIn.Domain.Entidades;
using DockIn.Domain.Enums;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

[Trait("Area", "ART")]
public sealed class ConcorrenciaArtigoTests(PostgreSqlFixture fixture) : IClassFixture<PostgreSqlFixture>
{
    private static readonly DateTimeOffset Agora = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(UnidadeMedida.Caixa, false, "UNIDADE_EM_USO")]
    [InlineData(UnidadeMedida.Unidade, true, "VALIDADE_EM_USO")]
    [Trait("TestCase", "TC-IT-ART-9901")]
    public async Task AtualizarAsync_LoteCriadoDepoisDaLeitura_RecusaAlteracaoIncompativel(
        UnidadeMedida unidade, bool requerValidade, string codigo)
    {
        // Arrange
        var id = await CriarArtigoAsync();
        await using var edicao = fixture.CreateContext();
        var artigo = await edicao.Artigos.SingleAsync(a => a.Id == id);
        await using var entrada = fixture.CreateContext();
        var artigoEntrada = await entrada.Artigos.SingleAsync(a => a.Id == id);
        var armazem = Armazem.Criar("Principal", null);
        entrada.Add(armazem);
        await entrada.SaveChangesAsync();
        entrada.Add(Lote.Criar(artigoEntrada, armazem, "LOTE", null, new DateOnly(2026, 11, 1)));
        await entrada.SaveChangesAsync();
        artigo.AlterarUnidade(unidade);
        artigo.AlterarExigenciaValidade(requerValidade);
        Func<Task> executar = () => new ArtigoRepository(edicao).AtualizarAsync(artigo);

        // Act
        var erro = await executar.Should().ThrowAsync<ConflitoException>();

        // Assert
        erro.Which.Codigo.Should().Be(codigo);
        await using var consulta = fixture.CreateContext();
        var guardado = await consulta.Artigos.SingleAsync(a => a.Id == id);
        guardado.Unidade.Should().Be(UnidadeMedida.Unidade);
        guardado.RequerValidade.Should().BeFalse();
    }

    [Theory]
    [InlineData(UnidadeMedida.Caixa, false)]
    [InlineData(UnidadeMedida.Unidade, true)]
    [Trait("TestCase", "TC-IT-ART-9902")]
    public async Task GuardarAsync_ArtigoAlteradoDepoisDePrepararLote_RecusaEntradaDesatualizada(
        UnidadeMedida unidade, bool requerValidade)
    {
        // Arrange
        var id = await CriarArtigoAsync();
        await using var entrada = fixture.CreateContext();
        var artigoEntrada = await entrada.Artigos.SingleAsync(a => a.Id == id);
        var armazem = Armazem.Criar("Principal", null);
        entrada.Add(armazem);
        await entrada.SaveChangesAsync();
        entrada.Add(Lote.Criar(artigoEntrada, armazem, "ANTIGO", null, new DateOnly(2026, 11, 1)));
        await using var edicao = fixture.CreateContext();
        var artigo = await edicao.Artigos.SingleAsync(a => a.Id == id);
        artigo.AlterarUnidade(unidade);
        artigo.AlterarExigenciaValidade(requerValidade);
        await new ArtigoRepository(edicao).AtualizarAsync(artigo);
        Func<Task> executar = () => new InventarioRepository(entrada).GuardarAsync();

        // Act
        await executar.Should().ThrowAsync<ConflitoException>();

        // Assert
        await using var consulta = fixture.CreateContext();
        (await consulta.Lotes.AnyAsync(l => l.ArtigoId == id)).Should().BeFalse();
    }

    [Fact]
    [Trait("TestCase", "TC-IT-ART-9903")]
    public async Task AtualizarAsync_LicitacaoCriadaDepoisDaLeitura_RecusaAlteracaoDaUnidade()
    {
        // Arrange
        var id = await CriarArtigoAsync();
        await using var edicao = fixture.CreateContext();
        var artigo = await edicao.Artigos.SingleAsync(a => a.Id == id);
        await using var criacao = fixture.CreateContext();
        var gestor = Utilizador.Criar("Gestor", $"gestor-{Guid.NewGuid()}@example.test", Perfil.GestorStock);
        criacao.Add(gestor);
        await criacao.SaveChangesAsync();
        var repository = new LicitacaoRepository(criacao);
        await using (var transacao = await repository.IniciarAsync())
        {
            var atual = await transacao.ObterArtigoAsync(id);
            await transacao.GuardarAsync(Licitacao.Criar(id, atual!.Unidade, 1m, gestor.Id, Agora, Agora.AddDays(1)));
            await transacao.ConfirmarAsync();
        }
        artigo.AlterarUnidade(UnidadeMedida.Caixa);
        Func<Task> executar = () => new ArtigoRepository(edicao).AtualizarAsync(artigo);

        // Act
        var erro = await executar.Should().ThrowAsync<ConflitoException>();

        // Assert
        erro.Which.Codigo.Should().Be("UNIDADE_EM_USO");
    }

    private async Task<long> CriarArtigoAsync()
    {
        await using var context = fixture.CreateContext();
        var artigo = Artigo.Criar("Artigo", null, UnidadeMedida.Unidade, false, 0m);
        context.Add(artigo);
        await context.SaveChangesAsync();
        return artigo.Id;
    }
}
