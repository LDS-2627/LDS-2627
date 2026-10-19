using DockIn.Domain.Models;

namespace DockIn.Application.Abstractions;

public interface IArmazemRepository
{
    Task<Armazem?> ObterPorIdAsync(long id);

    Task<(IEnumerable<Armazem> Itens, long Total)> ListarAsync(
        int numeroPagina,
        int tamanhoPagina,
        string? pesquisa,
        bool? ativo);

    Task AdicionarAsync(Armazem armazem);

    Task AtualizarAsync(Armazem armazem);
}