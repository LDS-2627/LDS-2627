using DockIn.Domain.Entities;
namespace DockIn.Application.Abstractions;

public interface ILigacaoRepository
{
    Task<LigacaoLocalizacao?> ObterLigacao(long localizacaoAId, long localizacaoBId);
    Task<IEnumerable<LigacaoLocalizacao>> ObterLigacoes(long armazemId);
    Task CriarLigacao(LigacaoLocalizacao ligacao);
    Task RemoverLigacao(LigacaoLocalizacao ligacao);
}