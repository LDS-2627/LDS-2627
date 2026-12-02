using DockIn.Domain.Entidades;

namespace DockIn.Application.Interfaces;

public interface IUtilizadorRepository
{
    Task<Utilizador?> ObterPorIdAsync(long id);
    Task<Utilizador?> ObterPorEmailAsync(string email);
    Task AdicionarAsync(Utilizador utilizador);
    Task RemoverAsync(Utilizador utilizador);
    Task GuardarAsync();

    Task<IEnumerable<Utilizador>> ListarPaginadosAsync(int pagina = 1, int tamanho = 30,
        string? pesquisa = null, bool? ativo = null);

    Task<long> ContarAsync(string? pesquisa = null, bool? ativo = null);

    // F001: protege o último Administrador ativo contra desativação ou mudança de perfil.
    Task<long> ContarAdministradoresAtivosAsync();
}