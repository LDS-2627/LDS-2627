
using DockIn.Domain.Enums;
using DockIn.Domain.Models;

namespace DockIn.Application.Abstractions;

public interface IArtigoRepository
{
    Task<Artigo?> ObterPorIdAsync(long id);

    Task<(IEnumerable<Artigo> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        string? pesquisa,
        bool? ativo);

    Task<Artigo?> ObterComBloqueioAsync(long id);

    Task<bool> TemReferenciasAsync(long artigoId);

    Task<IEnumerable<UnidadeMedida>> ListarUnidadesAsync();

    Task AdicionarAsync(Artigo artigo);

    Task AtualizarAsync(Artigo artigo);

    Task<bool> ExisteNomeAsync(string nome, long? excluirId = null);
}
