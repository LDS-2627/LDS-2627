using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;
using FluentAssertions;

namespace DockIn.Infrastructure.IntegrationTests.Repositories;

public sealed class LocalizacaoLigacaoRepositoryTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>, IAsyncLifetime
{
    public Task InitializeAsync()
    {
        return fixture.LimparAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    [Trait("TestCase", "TC-IT-LOC-47005")]
    [Fact]
    public async Task HasPendingModelChanges_AposMigracoes_DevolveFalse()
    {
        await using var context = fixture.CreateContext();

        context.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Trait("TestCase", "TC-IT-LOC-47004")]
    [Fact]
    public async Task ListarAsync_ComFiltroDeArmazemEEstado_ContaEPaginaNaBaseDeDados()
    {
        var norte = await CriarArmazemAsync("Norte");
        var sul = await CriarArmazemAsync("Sul");
        await using var context = fixture.CreateContext();
        var repository = new LocalizacaoRepository(context);
        var inativa = Localizacao.Criar(norte.Id, "C", "Rack");
        inativa.Inativar();
        await repository.AdicionarAsync(Localizacao.Criar(norte.Id, "A", "Rack"));
        await repository.AdicionarAsync(Localizacao.Criar(norte.Id, "B", "Rack"));
        await repository.AdicionarAsync(inativa);
        await repository.AdicionarAsync(Localizacao.Criar(sul.Id, "A", "Rack"));

        var (itens, total) = await repository.ListarAsync(2, 1, norte.Id, true);

        total.Should().Be(2);
        itens.Should().ContainSingle().Which.Codigo.Should().Be("B");
        (await repository.ListarAsync(9, 1, norte.Id, true)).Itens.Any().Should().BeFalse();
    }

    [Trait("TestCase", "TC-IT-LOC-47003")]
    [Fact]
    public async Task AdicionarAsync_ComCodigoRepetidoNoMesmoArmazem_Recusa()
    {
        var armazem = await CriarArmazemAsync("Norte");
        await using var context = fixture.CreateContext();
        var repository = new LocalizacaoRepository(context);
        await repository.AdicionarAsync(Localizacao.Criar(armazem.Id, "A", "Rack"));

        (await repository.CodigoExisteAsync(armazem.Id, "A")).Should().BeTrue();
        (await repository.CodigoExisteAsync(armazem.Id, "a")).Should().BeFalse();
        (await FluentActions.Awaiting(() => repository.AdicionarAsync(Localizacao.Criar(armazem.Id, "A", "Piso"))).Should().ThrowExactlyAsync<ConflitoException>()).Which.Codigo.Should().Be("REFERENCIA_DUPLICADA");
    }

    [Trait("TestCase", "TC-IT-LOC-47002")]
    [Fact]
    public async Task AdicionarAsync_ComLigacaoDuplicada_RecusaEPreservaListagemPorArmazem()
    {
        var armazem = await CriarArmazemAsync("Norte");
        var (a, b) = await CriarLocalizacoesAsync(armazem.Id, armazem.Id);
        await using var context = fixture.CreateContext();
        var repository = new LigacaoRepository(context);
        await repository.AdicionarAsync(LigacaoLocalizacao.Criar(a, b));

        // Um pedido concorrente usa o seu próprio contexto.
        await using var concorrente = fixture.CreateContext();
        await FluentActions.Awaiting(() => new LigacaoRepository(concorrente).AdicionarAsync(LigacaoLocalizacao.Criar(b, a))).Should().ThrowExactlyAsync<LigacaoDuplicadaException>();

        var (itens, total) = await repository.ListarAsync(1, 30, armazem.Id);
        total.Should().Be(1);
        (itens[0].LocalizacaoAId, itens[0].LocalizacaoBId).Should().Be((a.Id, b.Id));
        (await repository.ObterAsync(a.Id, b.Id)).Should().NotBeNull();
    }

    [Trait("TestCase", "TC-IT-LOC-47001")]
    [Fact]
    public async Task ExecuteSqlInterpolatedAsync_ComLigacaoEntreArmazens_RecusaPorChaveComposta()
    {
        var norte = await CriarArmazemAsync("Norte");
        var sul = await CriarArmazemAsync("Sul");
        var (a, b) = await CriarLocalizacoesAsync(norte.Id, sul.Id);
        await using var context = fixture.CreateContext();

        // O domínio já recusa este par; aqui confirma-se que a base de dados também o protege.
        var erro = (await FluentActions.Awaiting(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO public.ligacao_localizacao VALUES ({a.Id}, {b.Id}, {norte.Id})")).Should().ThrowExactlyAsync<PostgresException>()).Which;
        erro.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
    }

    private async Task<Armazem> CriarArmazemAsync(string nome)
    {
        await using var context = fixture.CreateContext();
        var armazem = Armazem.Criar(nome, null);
        await new ArmazemRepository(context).AdicionarAsync(armazem);
        return armazem;
    }

    private async Task<(Localizacao A, Localizacao B)> CriarLocalizacoesAsync(long armazemA, long armazemB)
    {
        await using var context = fixture.CreateContext();
        var repository = new LocalizacaoRepository(context);
        var a = Localizacao.Criar(armazemA, "A", "Rack");
        var b = Localizacao.Criar(armazemB, "B", "Rack");
        await repository.AdicionarAsync(a);
        await repository.AdicionarAsync(b);
        return (a, b);
    }
}
