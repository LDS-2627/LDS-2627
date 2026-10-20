using DockIn.Application.Exceptions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.IntegrationTests.Fixtures;
using DockIn.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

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

    [Fact]
    public async Task MigrationsCorrespondemAoModelo()
    {
        await using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task ListarFiltraContaEPaginaNaBaseDeDados()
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

        Assert.Equal(2, total);
        Assert.Equal("B", Assert.Single(itens).Codigo);
        Assert.False((await repository.ListarAsync(9, 1, norte.Id, true)).Itens.Any());
    }

    [Fact]
    public async Task CodigoRepetidoNoMesmoArmazemRecusado()
    {
        var armazem = await CriarArmazemAsync("Norte");
        await using var context = fixture.CreateContext();
        var repository = new LocalizacaoRepository(context);
        await repository.AdicionarAsync(Localizacao.Criar(armazem.Id, "A", "Rack"));

        Assert.True(await repository.CodigoExisteAsync(armazem.Id, "A"));
        Assert.False(await repository.CodigoExisteAsync(armazem.Id, "a"));
        await Assert.ThrowsAsync<CodigoLocalizacaoDuplicadoException>(
            () => repository.AdicionarAsync(Localizacao.Criar(armazem.Id, "A", "Piso")));
    }

    [Fact]
    public async Task LigacaoDuplicadaRecusadaEListadaPorArmazem()
    {
        var armazem = await CriarArmazemAsync("Norte");
        var (a, b) = await CriarLocalizacoesAsync(armazem.Id, armazem.Id);
        await using var context = fixture.CreateContext();
        var repository = new LigacaoRepository(context);
        await repository.AdicionarAsync(LigacaoLocalizacao.Criar(a, b));

        // Um pedido concorrente usa o seu próprio contexto.
        await using var concorrente = fixture.CreateContext();
        await Assert.ThrowsAsync<LigacaoDuplicadaException>(
            () => new LigacaoRepository(concorrente).AdicionarAsync(LigacaoLocalizacao.Criar(b, a)));

        var (itens, total) = await repository.ListarAsync(1, 30, armazem.Id);
        Assert.Equal(1, total);
        Assert.Equal((a.Id, b.Id), (itens[0].LocalizacaoAId, itens[0].LocalizacaoBId));
        Assert.NotNull(await repository.ObterAsync(a.Id, b.Id));
    }

    [Fact]
    public async Task ChaveCompostaImpedeLigacaoEntreArmazens()
    {
        var norte = await CriarArmazemAsync("Norte");
        var sul = await CriarArmazemAsync("Sul");
        var (a, b) = await CriarLocalizacoesAsync(norte.Id, sul.Id);
        await using var context = fixture.CreateContext();

        // O domínio já recusa este par; aqui confirma-se que a base de dados também o protege.
        var erro = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO public.ligacao_localizacao VALUES ({a.Id}, {b.Id}, {norte.Id})"));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, erro.SqlState);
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
