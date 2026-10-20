using DockIn.Domain.Models;

namespace DockIn.Application.Abstractions;

public interface ILigacaoRepository
{
    Task<LigacaoLocalizacao?> ObterAsync(long localizacaoAId, long localizacaoBId);

    Task<(IReadOnlyList<LigacaoLocalizacao> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        long? armazemId);

    Task AdicionarAsync(LigacaoLocalizacao ligacao);

    Task RemoverAsync(LigacaoLocalizacao ligacao);
}
