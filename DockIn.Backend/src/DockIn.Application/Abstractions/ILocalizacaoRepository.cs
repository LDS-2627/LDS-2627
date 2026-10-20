using DockIn.Domain.Models;

namespace DockIn.Application.Abstractions;

public interface ILocalizacaoRepository
{
    Task<Localizacao?> ObterPorIdAsync(long id);

    Task<(IReadOnlyList<Localizacao> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        long? armazemId,
        bool? ativa);

    Task<bool> CodigoExisteAsync(long armazemId, string codigo, long? excluirId = null);

    Task AdicionarAsync(Localizacao localizacao);

    Task AtualizarAsync(Localizacao localizacao);
}
