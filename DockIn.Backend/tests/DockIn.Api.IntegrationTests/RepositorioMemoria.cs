using DockIn.Application.Interfaces;
using DockIn.Domain.Entidades;

namespace DockIn.Api.IntegrationTests;

public sealed class RepositorioMemoria : IUtilizadorRepository
{
    private readonly List<Utilizador> _users = [];
    public int Gravacoes { get; private set; }
    public Task<Utilizador?> ObterUserId(long id) => Task.FromResult(_users.SingleOrDefault(u => u.Id == id));

    public Task<Utilizador?> ObterUserEmail(string email) =>
        Task.FromResult(_users.SingleOrDefault(u => u.EmailNormalizado == email));

    public Task CriarUser(Utilizador user)
    {
        typeof(Utilizador).GetProperty(nameof(Utilizador.Id))!.SetValue(user,
            _users.Count == 0 ? 1L : _users.Max(u => u.Id) + 1);
        _users.Add(user);
        return Task.CompletedTask;
    }

    public Task RemoverUser(Utilizador user)
    {
        _users.Remove(user);
        return Task.CompletedTask;
    }

    public Task GuardarAlteracoes()
    {
        Gravacoes++;
        return Task.CompletedTask;
    }

    private IEnumerable<Utilizador> Filtrar(string? pesquisa, bool? ativo) => _users.Where(u =>
        (!ativo.HasValue || u.Ativo == ativo.Value) && (string.IsNullOrWhiteSpace(pesquisa) ||
                                                        u.Nome.Contains(pesquisa, StringComparison.OrdinalIgnoreCase) ||
                                                        u.EmailNormalizado.Contains(pesquisa,
                                                            StringComparison.OrdinalIgnoreCase)));

    public Task<long> ContarUsers(string? pesquisa = null, bool? ativo = null) =>
        Task.FromResult(Filtrar(pesquisa, ativo).LongCount());

    public Task<IEnumerable<Utilizador>> ObterUsersPaginados(int pagina = 1, int tamanho = 30, string? pesquisa = null,
        bool? ativo = null)
        => Task.FromResult<IEnumerable<Utilizador>>(Filtrar(pesquisa, ativo).OrderBy(u => u.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho).ToArray());
}