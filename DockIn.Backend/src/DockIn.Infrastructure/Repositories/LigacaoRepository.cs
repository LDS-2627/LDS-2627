using DockIn.Application.Abstractions;
using DockIn.Domain.Exceptions;
using DockIn.Domain.Models;
using DockIn.Infrastructure.Persistence;

namespace DockIn.Infrastructure.Repositories;

public class LigacaoRepository(DadosEmMemoria dados) : ILigacaoRepository
{
    public Task<LigacaoLocalizacao?> ObterLigacao(long a, long b)
    {
        lock (dados.Sincronizacao)
            return Task.FromResult(dados.Ligacoes.SingleOrDefault(l => l.LocalizacaoAId == Math.Min(a, b) && l.LocalizacaoBId == Math.Max(a, b)));
    }

    public Task<IEnumerable<LigacaoLocalizacao>> ObterLigacoes(long armazemId)
    {
        lock (dados.Sincronizacao)
            return Task.FromResult<IEnumerable<LigacaoLocalizacao>>(dados.Ligacoes.Where(l => armazemId == 0 || l.ArmazemId == armazemId).ToList());
    }

    public Task CriarLigacao(LigacaoLocalizacao ligacao)
    {
        if (ligacao is null) throw new LigacaoInvalidaException("A ligação é obrigatória.");
        lock (dados.Sincronizacao)
        {
            if (!dados.Localizacoes.Any(l => l.LocalizacaoId == ligacao.LocalizacaoAId && l.ArmazemId == ligacao.ArmazemId) ||
               !dados.Localizacoes.Any(l => l.LocalizacaoId == ligacao.LocalizacaoBId && l.ArmazemId == ligacao.ArmazemId))
                throw new LigacaoInvalidaException("Os extremos devem existir no mesmo armazém.");
            if (dados.Ligacoes.Any(l => l.LocalizacaoAId == ligacao.LocalizacaoAId && l.LocalizacaoBId == ligacao.LocalizacaoBId))
                throw new LigacaoDuplicadaException("A ligação já existe.");
            dados.Ligacoes.Add(ligacao);
            return Task.CompletedTask;
        }
    }

    public Task RemoverLigacao(LigacaoLocalizacao ligacao)
    {
        if (ligacao is null) throw new LigacaoInvalidaException("A ligação é obrigatória.");
        lock (dados.Sincronizacao)
        {
            var atual = dados.Ligacoes.SingleOrDefault(l => l.ArmazemId == ligacao.ArmazemId &&
                l.LocalizacaoAId == ligacao.LocalizacaoAId && l.LocalizacaoBId == ligacao.LocalizacaoBId)
                ?? throw new LigacaoNaoEncontradaException("Ligação não encontrada.");
            dados.Ligacoes.Remove(atual);
            return Task.CompletedTask;
        }
    }
}
