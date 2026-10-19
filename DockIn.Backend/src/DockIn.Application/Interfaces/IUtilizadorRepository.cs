using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces;

public interface IUtilizadorRepository
{
    Task<Utilizador?> ObterUserId(long id);
    Task<Utilizador?> ObterUserEmail(string email);
    Task CriarUser(Utilizador user);
    Task RemoverUser(Utilizador user);
    Task GuardarAlteracoes();

    Task<IEnumerable<Utilizador>> ObterUsersPaginados(int pagina = 1, int tamanho = 30,
        string? pesquisa = null, bool? ativo = null);

    Task<long> ContarUsers(string? pesquisa = null, bool? ativo = null);
}