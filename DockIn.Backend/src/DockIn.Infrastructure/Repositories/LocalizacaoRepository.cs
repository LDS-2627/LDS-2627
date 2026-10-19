using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;

namespace DockIn.Infrastructure.Repositories;

public class LocalizacaoRepository(DadosEmMemoria dados) : ILocalizacaoRepository
{
    public Task<Localizacao?> ObterLocalizacao(long armazemId, long localizacaoId)
    {
        lock (dados.Sincronizacao)
            return Task.FromResult(dados.Localizacoes.SingleOrDefault(l => l.ArmazemId == armazemId && l.LocalizacaoId == localizacaoId));
    }

    public Task<IEnumerable<Localizacao>> ObterLocalizacaoPaginada(int pagina = 1, int tamanho = 5)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100 || ((long)pagina - 1) * tamanho > int.MaxValue)
            throw new LocalizacaoInvalidaException("Paginação inválida.");
        lock (dados.Sincronizacao)
            return Task.FromResult<IEnumerable<Localizacao>>(dados.Localizacoes.OrderBy(l => l.LocalizacaoId)
                .Skip((pagina - 1) * tamanho).Take(tamanho).ToList());
    }

    public Task<bool> CodigoExiste(long armazemId, string codigo, long ignorarId = 0)
    {
        lock (dados.Sincronizacao)
            return Task.FromResult(dados.Localizacoes.Any(l => l.ArmazemId == armazemId && l.Codigo == codigo && l.LocalizacaoId != ignorarId));
    }

    public Task<Localizacao> CriarLocalizacao(Localizacao localizacao)
    {
        if (localizacao is null) throw new LocalizacaoInvalidaException("A localização é obrigatória.");
        lock (dados.Sincronizacao)
        {
            if (dados.Localizacoes.Any(l => l.ArmazemId == localizacao.ArmazemId && l.Codigo == localizacao.Codigo))
                throw new CodigoLocalizacaoDuplicadoException("O código já existe neste armazém.");
            var criada = new Localizacao(dados.ProximoId++, localizacao.ArmazemId, localizacao.Codigo, localizacao.Tipo, localizacao.Ativo);
            dados.Localizacoes.Add(criada);
            return Task.FromResult(criada);
        }
    }

    // Os objetos consultados são referências em memória. Não existe gravação em disco ou transação.
    public Task GuardarAlteracoes() => Task.CompletedTask;

    public Task<IReadOnlyList<Localizacao>> ObterTodasAsync()
    {
        lock (dados.Sincronizacao) return Task.FromResult<IReadOnlyList<Localizacao>>(dados.Localizacoes.ToArray());
    }
    public Task<Localizacao?> ObterPorIdAsync(long id)
    {
        lock (dados.Sincronizacao) return Task.FromResult(dados.Localizacoes.SingleOrDefault(l => l.LocalizacaoId == id));
    }
}
